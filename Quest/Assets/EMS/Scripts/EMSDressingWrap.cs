using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Filtering;

namespace EMS.Training
{
    // The controller draws the accessible part of a pre-routed wrap across the pad.
    // Both ends live in the pad's frame so a moving patient cannot complete the pull.
    public sealed class EMSDressingWrap : MonoBehaviour
    {
        const float HalfSpan = .091f;
        const int Segments = 14;
        EMSPhysicalTool pad;
        Transform frame, tab, closure;
        XRSimpleInteractable grip;
        Mesh ribbon, fittedMesh;
        SkinnedMeshRenderer fitted;
        readonly Vector3[] points = new Vector3[(Segments+1)*2];
        Material fabric, accent;
        MeshRenderer closureFace;
        Transform hand, hip, knee;
        Vector3 gripOffset;
        bool crossedPad, nearClosure, interrupted;

        readonly Vector3[] route = new Vector3[Segments+1];
        Vector3 Path(float fraction)
        {
            float t=Mathf.Clamp01(fraction)*Segments;
            int first=Mathf.Min((int)t,Segments-1);
            return Vector3.Lerp(route[first],route[first+1],t-first);
        }
        void ShapeRoute()
        {
            var baked=new Mesh();
            fitted.BakeMesh(baked);
            var vertices=baked.vertices;
            float left=0,right=0;
            for(int i=0;i<vertices.Length;i++){
                vertices[i]=frame.InverseTransformPoint(fitted.transform.TransformPoint(vertices[i]));
                left=Mathf.Min(left,vertices[i].x);right=Mathf.Max(right,vertices[i].x);
            }
            Destroy(baked);
            left=Mathf.Clamp(left+.014f,-HalfSpan,-.055f);
            right=Mathf.Clamp(right-.014f,.055f,HalfSpan);
            for(int i=0;i<=Segments;i++){
                float x=Mathf.Lerp(left,right,i/(float)Segments);
                float surface=float.NegativeInfinity;
                foreach(var v in vertices)
                    if(Mathf.Abs(v.x-x)<.014f&&Mathf.Abs(v.z)<.03f)surface=Mathf.Max(surface,v.y);
                if(float.IsNegativeInfinity(surface))surface=i==0?-.032f:route[i-1].y-.004f;
                float edge=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.045f,.071f,Mathf.Abs(x)));
                float y=Mathf.Lerp(Mathf.Max(.015f,surface+.003f),surface+.003f,edge);
                route[i]=new Vector3(x,y,0);
            }
        }
        Quaternion Slope(float t)
        {
            var tangent=Path(t+.04f)-Path(t-.04f);
            return Quaternion.AngleAxis(Mathf.Atan2(tangent.y,tangent.x)*Mathf.Rad2Deg,Vector3.forward);
        }
        public void Initialize(EMSPhysicalTool tool, Material cloth, Material trim, Material highlight)
        {
            pad=tool; fabric=cloth; accent=highlight;
            frame=new GameObject("Dressing wrap").transform;
            frame.SetParent(transform,false);
            frame.gameObject.SetActive(false);

            tab=Block("Pull tab",frame,new Vector3(.030f,.005f,.044f),trim);
            var fold=GameObject.CreatePrimitive(PrimitiveType.Capsule);fold.name="Rolled fabric grip";
            fold.transform.SetParent(tab,false);fold.transform.localRotation=Quaternion.Euler(90,0,0);
            fold.transform.localScale=new Vector3(.013f,.026f,.013f);fold.transform.localPosition=new Vector3(-.008f,.006f,0);
            var solid=fold.GetComponent<Collider>();solid.enabled=false;Destroy(solid);fold.GetComponent<Renderer>().sharedMaterial=cloth;
            closure=Block("Hook and loop closure",frame,new Vector3(.030f,.004f,.048f),trim);
            closure.localPosition=Path(1);
            var patch=Block("Closure patch",closure,new Vector3(.024f,.003f,.048f),cloth);
            patch.localPosition=Vector3.up*.003f;closureFace=patch.GetComponentInChildren<MeshRenderer>(true);
            var hit=tab.gameObject.AddComponent<BoxCollider>();hit.isTrigger=true;hit.size=new Vector3(.048f,.035f,.066f);
            var body=tab.gameObject.AddComponent<Rigidbody>();body.isKinematic=true;body.useGravity=false;
            grip=tab.gameObject.AddComponent<XRSimpleInteractable>();grip.interactionLayers=1<<2;
            grip.colliders.Clear();grip.colliders.Add(hit);
            grip.selectEntered.AddListener(Grab);grip.selectExited.AddListener(Release);
            // A controller-sized near-grab overlaps both objects at the pull tab.
            // Preserve pad pickup at its centre and give the nearer tab first claim.
            pad.Grab.selectFilters.Add(new XRSelectFilterDelegate((interactor, _) =>
                !frame.gameObject.activeInHierarchy || pad.Completed || pad.Held ||
                (interactor.transform.position-tab.position).sqrMagnitude >=
                (interactor.transform.position-pad.transform.position).sqrMagnitude));

            var strip=new GameObject("Woven retention strip",typeof(MeshFilter),typeof(MeshRenderer));
            strip.transform.SetParent(frame,false);
            ribbon=new Mesh{name="Dressing wrap across pad"};ribbon.MarkDynamic();
            var triangles=new int[Segments*6];var uv=new Vector2[points.Length];
            for(int i=0;i<=Segments;i++){
                uv[2*i]=new Vector2(i/(float)Segments,0);uv[2*i+1]=new Vector2(i/(float)Segments,1);
                if(i==Segments)break;
                int a=2*i,j=6*i;
                triangles[j]=a;triangles[j+1]=a+1;triangles[j+2]=a+2;
                triangles[j+3]=a+2;triangles[j+4]=a+1;triangles[j+5]=a+3;
            }
            ribbon.vertices=points;ribbon.triangles=triangles;ribbon.uv=uv;
            strip.GetComponent<MeshFilter>().sharedMesh=ribbon;strip.GetComponent<MeshRenderer>().sharedMaterial=fabric;
            Draw(0);
        }
        static Transform Block(string name,Transform parent,Vector3 size,Material material)
        {
            var root=new GameObject(name).transform;root.SetParent(parent,false);
            var mesh=GameObject.CreatePrimitive(PrimitiveType.Cube);mesh.name="Fabric";mesh.transform.SetParent(root,false);
            mesh.transform.localScale=size;var collider=mesh.GetComponent<Collider>();collider.enabled=false;Destroy(collider);
            mesh.GetComponent<MeshRenderer>().sharedMaterial=material;
            return root;
        }
        public void Stage(Transform thigh,Transform shin)
        {
            if(!thigh||!shin)return;
            hip=thigh;knee=shin;
            var along=Vector3.ProjectOnPlane(shin.position-thigh.position,transform.up);
            if(along.sqrMagnitude>.0001f)frame.rotation=Quaternion.LookRotation(along,transform.up);
            interrupted=false;crossedPad=false;nearClosure=false;
            if(!Fit())return;
            ShapeRoute();
            closure.localPosition=Path(1);closure.localRotation=Slope(1);
            grip.enabled=true;frame.gameObject.SetActive(true);Draw(0);
        }
        void Grab(SelectEnterEventArgs args)
        {
            if(!pad.Station.Active||pad.Completed)return;
            hand=args.interactorObject.transform;
            gripOffset=frame.InverseTransformPoint(hand.position)-tab.localPosition;
            interrupted=false;crossedPad=false;nearClosure=false;
            pad.Station.WrapHint("Pull the tab over the pad.");
        }
        void Sample()
        {
            var local=frame.InverseTransformPoint(hand.position)-gripOffset;
            float progress=Mathf.InverseLerp(route[0].x,route[Segments].x,local.x);
            float distance=Vector3.Distance(local,Path(progress));
            if(distance>.115f){interrupted=true;Draw(0);return;}
            if(distance<.065f && progress>.28f && progress<.75f)crossedPad=true;
            bool atPatch=crossedPad&&Vector3.Distance(local,Path(1))<.044f;
            if(atPatch&&!nearClosure){
                pad.Station.WrapHint("Release on the patch.");
                var node=hand.name.Contains("Left")?UnityEngine.XR.XRNode.LeftHand:UnityEngine.XR.XRNode.RightHand;
                var device=UnityEngine.XR.InputDevices.GetDeviceAtXRNode(node);
                if(device.isValid)device.SendHapticImpulse(0,.22f,.04f);
            }
            nearClosure=atPatch;
            Draw(nearClosure?1:progress);
        }
        public void Tick(bool active)
        {
            if(!frame.gameObject.activeSelf)return;
            if(pad.Completed){grip.enabled=false;return;}
            if(!active&&hand){interrupted=true;nearClosure=false;Draw(0);}
            if(grip.enabled!=active)grip.enabled=active;
            if(active&&hand&&!interrupted)Sample();
        }
        void Release(SelectExitEventArgs args)
        {
            bool attempt=hand&&!args.isCanceled&&!interrupted&&pad.Station.Active&&pad.Attached;
            if(attempt)Sample();
            hand=null;
            if(attempt&&!interrupted&&nearClosure&&fitted){
                pad.Completed=true;
                pad.Station.Owner.Case.ApplyVirtualTreatment("dressing");
                pad.Station.WrapHint("Dressing fastened.");Draw(1);
            }else Draw(0);
            crossedPad=false;nearClosure=false;
        }
        bool Fit()
        {
            Vector3 along=(knee.position-hip.position).normalized;
            var centre=hip.position+along*Vector3.Dot(frame.position-hip.position,along);
            var normal=Vector3.ProjectOnPlane(frame.position-centre,along);
            if(normal.sqrMagnitude<.0001f)return false;
            fitted=EMSCuffSurface.CreateBand(pad.Station.Owner.patient,new Pose(centre,Quaternion.LookRotation(normal,along)),
                hip.name.EndsWith(".L")?".L":".R","leg",.042f,.19f,.004f,fabric,out fittedMesh,out _,out _);
            if(!fitted)return false;
            fitted.name="Fitted dressing wrap";fittedMesh.name="Conforming dressing fabric";
            return true;
        }
        void Draw(float amount)
        {
            float end=Mathf.Lerp(.02f,1,amount);
            for(int i=0;i<=Segments;i++){
                var centre=Path(i*end/Segments);
                points[2*i]=centre-Vector3.forward*.022f;
                points[2*i+1]=centre+Vector3.forward*.022f;
            }
            ribbon.vertices=points;ribbon.RecalculateNormals();ribbon.RecalculateBounds();
            tab.localPosition=Path(amount);tab.localRotation=Slope(amount);
            closureFace.sharedMaterial=nearClosure||pad.Completed?accent:fabric;
        }
        public void Clear()
        {
            if(!frame)return;
            interrupted=true;hand=null;crossedPad=false;nearClosure=false;
            frame.gameObject.SetActive(false);
            if(fitted)Destroy(fitted.gameObject);if(fittedMesh)Destroy(fittedMesh);
            fitted=null;fittedMesh=null;
        }
        void OnDestroy(){Clear();if(ribbon)Destroy(ribbon);}
    }
}
