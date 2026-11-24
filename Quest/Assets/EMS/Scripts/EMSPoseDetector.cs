using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Unity.InferenceEngine;
using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace EMS.Training
{
    // Image observations only. A pixel/learned depth is not a room-space body pose.
    public sealed class EMSPoseObservation
    {
        public long Sequence;
        public double CaptureTimestamp;
        public Vector2Int ImageSize;
        public float DetectionConfidence,PoseConfidence,Milliseconds;
        public Vector2 Center;
        public float Radius;
        public readonly Vector2[] Pixels=new Vector2[33]; // original image, bottom-left origin
        public readonly float[] Visibility=new float[33],Presence=new float[33];
        public bool HasPose;
        public bool Visible(int joint,float minimum=.65f)=>HasPose&&joint>=0&&joint<33&&Visibility[joint]>=minimum&&Presence[joint]>=minimum
            &&Pixels[joint].x>=0&&Pixels[joint].y>=0&&Pixels[joint].x<ImageSize.x&&Pixels[joint].y<ImageSize.y;
    }

    // One bounded inference at a time; caller owns an immutable texture until completion.
    // Nothing records or transmits camera images. Models are loaded only by an opt-in caller.
    public sealed class EMSPoseDetector:IDisposable
    {
        const int DetectorSize=224,LandmarkSize=256,AnchorCount=2254;
        readonly Vector2[] anchors=new Vector2[AnchorCount];
        Worker detector,landmarker;
        Tensor<float> detectorInput,landmarkInput;
        ComputeShader sampler;
        readonly int kernel;
        bool disposed;
        public bool Busy {get;private set;}
        public float MinimumDetection=.70f,MinimumPose=.70f;

        public struct Crop
        {
            public Vector2 Origin,X,Y;
            public Vector2 Map(Vector2 point)=>Origin+X*point.x+Y*point.y;
            public static Crop Square(int width,int height,int resolution)
            {
                float side=Mathf.Max(width,height),scale=side/resolution;
                return new Crop{Origin=new Vector2((width-side)*.5f,(height+side)*.5f),X=new Vector2(scale,0),Y=new Vector2(0,-scale)};
            }
            public static Crop Body(Vector2 center,Vector2 direction,float radius)
            {
                var up=direction.normalized;float scale=radius/(LandmarkSize*.5f);
                var x=new Vector2(up.y,-up.x)*scale;var y=-up*scale;
                return new Crop{X=x,Y=y,Origin=center-(x+y)*(LandmarkSize*.5f)};
            }
        }

        public EMSPoseDetector(ModelAsset detectionModel,ModelAsset landmarkModel,TextAsset anchorData,ComputeShader imageSampler)
        {
            if(!detectionModel||!landmarkModel||!anchorData||!imageSampler)throw new ArgumentException("Pose models, anchors and sampler are required");
            if(!SystemInfo.supportsComputeShaders)throw new NotSupportedException("Pose inference requires compute shaders");
            var lines=anchorData.text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
            if(lines.Length!=AnchorCount)throw new ArgumentException("Unexpected detector anchor count");
            for(int i=0;i<AnchorCount;i++){var values=lines[i].Split(',');anchors[i]=new Vector2(float.Parse(values[0],CultureInfo.InvariantCulture),float.Parse(values[1],CultureInfo.InvariantCulture));}
            try
            {
                sampler=UnityEngine.Object.Instantiate(imageSampler);kernel=sampler.FindKernel("PrepareRGB");
                if(!sampler.IsSupported(kernel))throw new NotSupportedException("Pose image sampler failed to compile or is unsupported");
                var model=ModelLoader.Load(detectionModel);var graph=new FunctionalGraph();var input=graph.AddInput(model,0);var output=Functional.Forward(model,input);
                var best=Functional.ArgMax(output[1],1).Squeeze();
                detector=new Worker(graph.Compile(best,Functional.IndexSelect(output[0],1,best),Functional.Sigmoid(Functional.IndexSelect(output[1],1,best))),BackendType.GPUCompute);
                landmarker=new Worker(ModelLoader.Load(landmarkModel),BackendType.GPUCompute);
                detectorInput=new Tensor<float>(new TensorShape(1,DetectorSize,DetectorSize,3));
                landmarkInput=new Tensor<float>(new TensorShape(1,LandmarkSize,LandmarkSize,3));
            }
            catch{Release();throw;}
        }
        void Sample(Texture image,Tensor<float> input,Crop crop)
        {
            var data=ComputeTensorData.Pin(input,false);
            sampler.SetTexture(kernel,"Source",image);sampler.SetBuffer(kernel,"RGB",data.buffer);
            sampler.SetInt("Size",input.shape[1]);sampler.SetVector("ImageSize",new Vector4(image.width,image.height,0,0));
            sampler.SetVector("CropX",new Vector4(crop.X.x,crop.Y.x,crop.Origin.x,0));sampler.SetVector("CropY",new Vector4(crop.X.y,crop.Y.y,crop.Origin.y,0));
            sampler.SetInt("EncodeSRGB",QualitySettings.activeColorSpace==ColorSpace.Linear&&GraphicsFormatUtility.IsSRGBFormat(image.graphicsFormat)?1:0);
            sampler.Dispatch(kernel,(input.shape[1]+7)/8,(input.shape[2]+7)/8,1);
        }
        static float Probability(float logit)=>1f/(1f+Mathf.Exp(-Mathf.Clamp(logit,-80,80)));
        public async Task<EMSPoseObservation> DetectAsync(Texture image,long sequence,double captureTimestamp,CancellationToken cancellation=default)
        {
            if(disposed)throw new ObjectDisposedException(nameof(EMSPoseDetector));
            if(Busy)throw new InvalidOperationException("A pose frame is already in flight");
            if(!image||image.width<32||image.height<32)throw new ArgumentException("Invalid camera frame");
            cancellation.ThrowIfCancellationRequested();Busy=true;
            var watch=System.Diagnostics.Stopwatch.StartNew();
            var result=new EMSPoseObservation{Sequence=sequence,CaptureTimestamp=captureTimestamp,ImageSize=new Vector2Int(image.width,image.height)};
            try
            {
                var full=Crop.Square(image.width,image.height,DetectorSize);Sample(image,detectorInput,full);detector.Schedule(detectorInput);
                using var index=(Tensor<int>)await detector.PeekOutput(0).ReadbackAndCloneAsync();
                using var box=(Tensor<float>)await detector.PeekOutput(1).ReadbackAndCloneAsync();
                using var confidence=(Tensor<float>)await detector.PeekOutput(2).ReadbackAndCloneAsync();
                cancellation.ThrowIfCancellationRequested();if(disposed)throw new OperationCanceledException();
                result.DetectionConfidence=confidence[0];
                if(!float.IsFinite(confidence[0])||confidence[0]<MinimumDetection||index[0]<0||index[0]>=AnchorCount)return result;
                var origin=anchors[index[0]]*DetectorSize;
                var center=full.Map(origin+new Vector2(box[4],box[5]));var guide=full.Map(origin+new Vector2(box[6],box[7]));
                float radius=Vector2.Distance(center,guide)*1.25f;
                if(!float.IsFinite(radius)||radius<12||radius>Mathf.Max(image.width,image.height)*2)return result;
                result.Center=center;result.Radius=radius;var crop=Crop.Body(center,guide-center,radius);
                Sample(image,landmarkInput,crop);landmarker.Schedule(landmarkInput);
                using var landmarks=(Tensor<float>)await landmarker.PeekOutput("Identity").ReadbackAndCloneAsync();
                using var presence=(Tensor<float>)await landmarker.PeekOutput("Identity_1").ReadbackAndCloneAsync();
                cancellation.ThrowIfCancellationRequested();if(disposed)throw new OperationCanceledException();
                result.PoseConfidence=presence[0];
                if(!float.IsFinite(presence[0])||presence[0]<MinimumPose||landmarks.shape.length<165)return result;
                result.HasPose=true;
                for(int i=0;i<33;i++)
                {
                    result.Pixels[i]=crop.Map(new Vector2(landmarks[i*5],landmarks[i*5+1]));
                    result.Visibility[i]=Probability(landmarks[i*5+3]);result.Presence[i]=Probability(landmarks[i*5+4]);
                    if(!float.IsFinite(result.Pixels[i].x)||!float.IsFinite(result.Pixels[i].y)||!float.IsFinite(result.Visibility[i])||!float.IsFinite(result.Presence[i])){result.HasPose=false;break;}
                }
                return result;
            }
            finally{watch.Stop();result.Milliseconds=(float)watch.Elapsed.TotalMilliseconds;Busy=false;if(disposed)Release();}
        }
        public void Dispose(){disposed=true;if(!Busy)Release();}
        void Release(){detector?.Dispose();landmarker?.Dispose();detectorInput?.Dispose();landmarkInput?.Dispose();detector=null;landmarker=null;detectorInput=null;landmarkInput=null;if(sampler)UnityEngine.Object.Destroy(sampler);sampler=null;}
    }
}
