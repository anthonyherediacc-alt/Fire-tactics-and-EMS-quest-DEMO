using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using EMS.Training;

// Reference-informed keyframing, not motion capture or a clinical physiology model.
// Animation uses Unity's native clips and Playables; the supported torso/legs remain fixed.
public static class EMSClipAuthoring
{
    const string Folder = "Assets/EMS/GroundDemo/Animations";
    const float Duration = 24;
    public static void Build(EMSTrainingController controller)
        => Build(controller, Folder, true);
    public static void Build(EMSTrainingController controller, string folder, bool saveSharedPrefab)
    {
        System.IO.Directory.CreateDirectory(folder);
        var motion = controller.patient.GetComponent<EMSPatientRigMotion>();
        motion.RestorePose();
        var root = controller.patient.Find(EMSRigSetup.ModelName);
        var bones = root.GetComponentsInChildren<Transform>(true);
        var clips = new AnimationClip[3];
        for (int state=0; state<3; state++)
        {
            var name = ((DemoPatientState)state).ToString();
            string path = folder+"/"+name+".anim";
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (!clip) { clip=new AnimationClip(); AssetDatabase.CreateAsset(clip,path); }
            clip.ClearCurves(); clip.name=name; clip.frameRate=30; clip.wrapMode=WrapMode.Loop;
            float strength=state==1?.1f:state==2?.4f:1;
            foreach(var bone in bones)
            {
                Vector3 axis; float amplitude; Func<float,float> envelope;
                string n=bone.name;
                if(n=="head" || n=="neck01")
                {
                    axis=bone.InverseTransformDirection(controller.patient.forward); amplitude=(n=="head"?12f:2.2f)*strength;
                    // Look, settle, hold; unequal spacing avoids a mechanical oscillator.
                    envelope=t=>Track(t,new[]{0f,.35f,1.5f,3f,5.2f,7.8f,9.4f,11.6f,13.8f,16.2f,18.4f,20.5f,22.3f,24f},new[]{0f,.1f,.8f,.8f,.1f,-.15f,-1f,-1f,-.15f,.6f,.6f,-.25f,0f,0f});
                }
                else if(n.StartsWith("lowerarm01") || n.StartsWith("wrist"))
                {
                    bool left=n.EndsWith(".L");
                    // Flex the supported elbow upward in patient space. The old
                    // local-up rotation mostly twisted the forearm and was hard
                    // to see from the default demo view.
                    axis=n.StartsWith("wrist")?Vector3.right:bone.InverseTransformDirection(controller.patient.right);
                    amplitude=(n.StartsWith("wrist")?4f*(left?1:-1):12f)*strength;
                    envelope=t=>Mathf.Max(Gesture(t,left?.65f:5.1f,1.1f,.9f,2f),Gesture(t,left?12.1f:18.1f,1.1f,.9f,2f));
                }
                else if(n.StartsWith("finger") && !n.StartsWith("finger1") && n.Contains("-"))
                {
                    bool left=n.EndsWith(".L");int finger=n[6]-'0';
                    axis=Vector3.right; amplitude=(n.Contains("-1")?11f:16f)*strength;
                    envelope=t=>Mathf.Max(Gesture(t,(left?.45f:4.9f)+finger*.08f,1.3f,.9f,2f),Gesture(t,(left?11.9f:17.9f)+finger*.08f,1.3f,.9f,2f));
                }
                else continue;
                string binding=AnimationUtility.CalculateTransformPath(bone,root);
                var curves=new[]{new AnimationCurve(),new AnimationCurve(),new AnimationCurve(),new AnimationCurve()};
                Quaternion previous=bone.localRotation;
                // Sparse pose keys stay editable and avoid oversized per-frame curve data.
                float[] keyTimes;
                if(n=="head"||n=="neck01")keyTimes=new[]{0f,.35f,1.5f,3f,5.2f,7.8f,9.4f,11.6f,13.8f,16.2f,18.4f,20.5f,22.3f,24f};
                else if(n.StartsWith("finger"))
                {
                    float start=(n.EndsWith(".L")?.45f:4.9f)+(n[6]-'0')*.08f;
                    float again=(n.EndsWith(".L")?11.9f:17.9f)+(n[6]-'0')*.08f;
                    keyTimes=new[]{0f,start,start+1.3f,start+2.2f,start+4.2f,again,again+1.3f,again+2.2f,again+4.2f,24f};
                }
                else
                {
                    float start=n.EndsWith(".L")?.65f:5.1f;float again=n.EndsWith(".L")?12.1f:18.1f;
                    keyTimes=new[]{0f,start,start+1.1f,start+2f,start+4f,again,again+1.1f,again+2f,again+4f,24f};
                }
                foreach(float time in keyTimes)
                {
                    var q=bone.localRotation*Quaternion.AngleAxis(amplitude*envelope(time),axis);
                    if(Quaternion.Dot(previous,q)<0)q=new Quaternion(-q.x,-q.y,-q.z,-q.w);
                    previous=q;
                    curves[0].AddKey(new Keyframe(time,q.x,0,0));curves[1].AddKey(new Keyframe(time,q.y,0,0));curves[2].AddKey(new Keyframe(time,q.z,0,0));curves[3].AddKey(new Keyframe(time,q.w,0,0));
                }
                for(int component=0;component<4;component++)
                    AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(binding,typeof(Transform),"m_LocalRotation."+"xyzw"[component]),curves[component]);
            }
            foreach(var body in root.GetComponentsInChildren<SkinnedMeshRenderer>().Where(r=>r.sharedMesh.GetBlendShapeIndex("eyeBlinkLeft")>=0))
            foreach(string blink in new[]{"eyeBlinkLeft","eyeBlinkRight"})
            {
                if(body.sharedMesh.GetBlendShapeIndex(blink)<0)continue;
                var curve=new AnimationCurve(new Keyframe(0,0,0,0));
                // Published eyelid targets, with authored (not clinically measured) timing.
                foreach(float start in new[]{2.68f,6.4f,11.8f,17.3f,22.1f})
                {
                    curve.AddKey(new Keyframe(start,0,0,0));curve.AddKey(new Keyframe(start+.08f,100,0,0));
                    curve.AddKey(new Keyframe(start+.12f,100,0,0));curve.AddKey(new Keyframe(start+.26f,0,0,0));
                }
                curve.AddKey(new Keyframe(24,0,0,0));
                AnimationUtility.SetEditorCurve(clip,EditorCurveBinding.FloatCurve(AnimationUtility.CalculateTransformPath(body.transform,root),typeof(SkinnedMeshRenderer),"blendShape."+blink),curve);
            }
            clip.EnsureQuaternionContinuity();
            var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;settings.loopBlend=false;AnimationUtility.SetAnimationClipSettings(clip,settings);
            EditorUtility.SetDirty(clip);clips[state]=clip;
        }
        motion.clips=clips; motion.Bind(root);
        EditorUtility.SetDirty(motion);
        if(saveSharedPrefab)UnityEditor.PrefabUtility.SaveAsPrefabAsset(controller.patient.gameObject,"Assets/EMS/GroundDemo/Patient.prefab");
    }
    static float Smooth(float x){x=Mathf.Clamp01(x);return x*x*x*(x*(x*6-15)+10);}
    static float Gesture(float time,float start,float rise,float hold,float fall)
    { if(time<start)return 0;if(time<start+rise)return Smooth((time-start)/rise);if(time<start+rise+hold)return 1;return 1-Smooth((time-start-rise-hold)/fall); }
    static float Track(float time,float[] times,float[] values)
    { for(int i=1;i<times.Length;i++)if(time<=times[i])return Mathf.Lerp(values[i-1],values[i],Smooth((time-times[i-1])/(times[i]-times[i-1])));return values[values.Length-1]; }
}

