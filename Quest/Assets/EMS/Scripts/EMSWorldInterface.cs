using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace EMS.Training
{
    public sealed class EMSWorldInterface:MonoBehaviour
    {
        public const float WidthMeters=1.0f;
        EMSTrainingController owner;
        Canvas canvas;
        Material backingMaterial;
        Vector3 patientLocalPosition;
        Quaternion patientLocalRotation;
        int placementRevision=-1;
        bool docked,hadPlacement,setupTrackingSeen;
        float panelScale=1f;
        public EMSPanelHandle MoveHandle {get;private set;}
        public bool Docked=>docked;
        public Canvas Canvas=>canvas;
        public float PhysicalWidth=>owner&&owner.DemoMode?.72f*panelScale:WidthMeters;
        public void Initialize(EMSTrainingController controller)
        {
            owner=controller;canvas=GetComponent<Canvas>();canvas.renderMode=RenderMode.WorldSpace;canvas.worldCamera=owner.viewCamera;
            var rect=(RectTransform)transform;rect.sizeDelta=owner.DemoMode?new Vector2(640,owner.HeadsetMode?420:360):new Vector2(640,720);rect.pivot=new Vector2(.5f,.5f);
            transform.localScale=Vector3.one*(PhysicalWidth/640f);
            if(owner.DemoMode&&!owner.HeadsetMode)BuildSpatialBacking();
            if(owner.HeadsetMode)MoveHandle=EMSPanelHandle.Create(canvas,314,370,292,RememberPatientOffset);
            BringToCamera();
        }
        public void SetPanelScale(float requestedScale)
        {
            panelScale=Mathf.Clamp(requestedScale,1f,1.25f);
            transform.localScale=Vector3.one*(PhysicalWidth/640f);
        }
        void BuildSpatialBacking()
        {
            // A shallow matte edge provides a depth cue without adding controls.
            // Its pose is the canvas pose: no separate billboard or camera follow.
            var plate=GameObject.CreatePrimitive(PrimitiveType.Cube);plate.name="Spatial panel backing";
            plate.transform.SetParent(transform,false);plate.transform.localPosition=new Vector3(0,0,9);
            plate.transform.localScale=new Vector3(650,370,14);
            Destroy(plate.GetComponent<Collider>());
            var template=Resources.Load<Material>("Materials/SpatialPanelBacking");
            backingMaterial=template?new Material(template):new Material(Shader.Find("Universal Render Pipeline/Lit"));
            backingMaterial.color=new Color32(24,36,38,255);backingMaterial.SetFloat("_Smoothness",.1f);
            var renderer=plate.GetComponent<Renderer>();renderer.sharedMaterial=backingMaterial;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;
        }
        public void BringToCamera()
        {
            if(!owner||!owner.viewCamera)return;
            var view=owner.viewCamera;var camera=view.transform;var rect=(RectTransform)transform;
            float halfHeight=PhysicalWidth*rect.rect.height/rect.rect.width*.5f;
            float tangent=Mathf.Tan(Mathf.Clamp(view.fieldOfView,10,150)*.5f*Mathf.Deg2Rad);
            float fit=Mathf.Max(halfHeight/tangent,PhysicalWidth*.5f/(tangent*Mathf.Max(.1f,view.aspect)))*1.16f;
            float distance=Mathf.Max(owner.DemoMode?1.0f:1.25f,fit);
            Vector3 center=camera.position+camera.forward*distance;
            Quaternion facing=owner.DemoMode?camera.rotation*Quaternion.Euler(0,12,0):camera.rotation;
            SetPose(center,facing);
            // Choose among visible horizontal locations only when explicitly recalled.
            // The projected patient rectangle is a geometric avoidance aid, not gaze.
            if(owner.DemoMode&&owner.patient.gameObject.activeInHierarchy&&TryPatientBounds(view,out var patientBounds))
            {
                float halfViewWidth=distance*tangent*view.aspect;
                float shift=Mathf.Max(0,halfViewWidth*.92f-PhysicalWidth*.5f);
                float verticalShift=Mathf.Max(0,distance*tangent*.88f-halfHeight);
                float best=Overlap(PanelBounds(view),patientBounds);
                Vector3 bestPosition=center;
                foreach(float vertical in new[]{0f,1f,-1f})
                foreach(float side in new[]{1f,-1f,0f})
                {
                    var candidate=center+camera.right*(shift*side)+camera.up*(verticalShift*vertical);SetPose(candidate,facing);
                    var bounds=PanelBounds(view);float score=Overlap(bounds,patientBounds);
                    if(bounds.xMin>=.02f&&bounds.xMax<=.98f&&bounds.yMin>=.02f&&bounds.yMax<=.98f&&score<best){best=score;bestPosition=candidate;}
                }
                SetPose(bestPosition,facing);
            }
            RememberPatientOffset();
        }
        Rect PanelBounds(Camera camera)
        {
            var corners=new Vector3[4];((RectTransform)transform).GetWorldCorners(corners);
            Vector2 min=Vector2.one*float.MaxValue,max=Vector2.one*float.MinValue;
            foreach(var corner in corners){var p=(Vector2)camera.WorldToViewportPoint(corner);min=Vector2.Min(min,p);max=Vector2.Max(max,p);}
            return Rect.MinMaxRect(min.x,min.y,max.x,max.y);
        }
        bool TryPatientBounds(Camera camera,out Rect result)
        {
            Vector2 min=Vector2.one*float.MaxValue,max=Vector2.one*float.MinValue;bool any=false;
            foreach(var renderer in owner.patient.GetComponentsInChildren<Renderer>())
            {
                if(!renderer.enabled||renderer.name.Contains("Ground contact")||renderer is LineRenderer)continue;
                var bounds=renderer.bounds;
                for(int n=0;n<8;n++)
                {
                    var p=camera.WorldToViewportPoint(bounds.center+Vector3.Scale(bounds.extents,new Vector3((n&1)==0?-1:1,(n&2)==0?-1:1,(n&4)==0?-1:1)));
                    if(p.z<=0)continue;any=true;min=Vector2.Min(min,(Vector2)p);max=Vector2.Max(max,(Vector2)p);
                }
            }
            result=Rect.MinMaxRect(Mathf.Clamp01(min.x),Mathf.Clamp01(min.y),Mathf.Clamp01(max.x),Mathf.Clamp01(max.y));return any;
        }
        static float Overlap(Rect a,Rect b)=>Mathf.Max(0,Mathf.Min(a.xMax,b.xMax)-Mathf.Max(a.xMin,b.xMin))*Mathf.Max(0,Mathf.Min(a.yMax,b.yMax)-Mathf.Max(a.yMin,b.yMin));
        void DockBesidePatient()
        {
            if(owner.DemoMode){DockDemoBesidePatient();return;}
            var patient=owner.patient;var camera=owner.viewCamera.transform;
            var right=Vector3.ProjectOnPlane(patient.right,Vector3.up).normalized;if(right.sqrMagnitude<.1f)right=Vector3.right;
            float side=Vector3.Dot(camera.position-patient.position,right)>=0?1:-1;
            var position=patient.position+right*(side*(owner.DemoMode?.95f:1.3f))+Vector3.up*(owner.DemoMode?.80f:1.05f);
            var away=position-camera.position;SetPose(position,away.sqrMagnitude>.01f?Quaternion.LookRotation(away,Vector3.up):camera.rotation);RememberPatientOffset();
        }
        void DockDemoBesidePatient()
        {
            var camera=owner.viewCamera;var patient=owner.patient;
            bool hasPatient=TryPatientBounds(camera,out var patientBounds);
            float best=float.MaxValue;Vector3 position=patient.position+Vector3.right*.9f+Vector3.up*.85f;Quaternion facing=patient.rotation;
            // Candidates are physical positions beside the body, not viewport
            // edges. Pick once after placement; walking does not move or rotate it.
            foreach(float side in new[]{1f,-1f})foreach(float along in new[]{-.30f,.25f})
            {
                var candidate=patient.TransformPoint(new Vector3(side*.90f,owner.HeadsetMode?1.20f:.85f,along));
                if(camera.WorldToViewportPoint(candidate).z<=.1f)continue;
                var away=Vector3.ProjectOnPlane(candidate-camera.transform.position,Vector3.up);
                var rotation=away.sqrMagnitude>.01f?Quaternion.LookRotation(away,Vector3.up)*Quaternion.Euler(12,side*12,0):patient.rotation;
                SetPose(candidate,rotation);var bounds=PanelBounds(camera);
                float outside=Mathf.Max(0,.025f-bounds.xMin)+Mathf.Max(0,bounds.xMax-.975f)+Mathf.Max(0,.025f-bounds.yMin)+Mathf.Max(0,bounds.yMax-.975f);
                float score=(hasPatient?Overlap(bounds,patientBounds)*100:0)+outside*10+Vector3.Distance(candidate,camera.transform.position)*.001f;
                if(score<best){best=score;position=candidate;facing=rotation;}
            }
            SetPose(position,facing);RememberPatientOffset();
        }
        internal void ReturnToPatient(){DockBesidePatient();}
        public void SetExternalPose(Vector3 position,Quaternion rotation){SetPose(position,rotation);RememberPatientOffset();}
        void SetPose(Vector3 position,Quaternion rotation){transform.SetPositionAndRotation(position,rotation);}
        void RememberPatientOffset()
        {
            if(!owner||!owner.patient){docked=false;return;}
            docked=owner.Placement&&owner.Placement.HasPlacement;if(!docked)return;
            patientLocalPosition=owner.patient.InverseTransformPoint(transform.position);patientLocalRotation=Quaternion.Inverse(owner.patient.rotation)*transform.rotation;
        }
        void LateUpdate()
        {
            if(!owner||!owner.Placement||MoveHandle&&MoveHandle.Moving)return;var placement=owner.Placement;
            bool tracked=owner.DesktopPreview||ARSession.state==ARSessionState.SessionTracking;
            if(!placement.HasPlacement)
            {
                if(hadPlacement||(!setupTrackingSeen&&tracked))BringToCamera();
                docked=false;placementRevision=-1;setupTrackingSeen=tracked;
            }
            else
            {
                if(placementRevision!=placement.Revision){DockBesidePatient();placementRevision=placement.Revision;}
                if(docked)SetPose(owner.patient.TransformPoint(patientLocalPosition),owner.patient.rotation*patientLocalRotation);
            }
            hadPlacement=placement.HasPlacement;
        }
        void OnDestroy(){if(backingMaterial)Destroy(backingMaterial);}
    }
}
