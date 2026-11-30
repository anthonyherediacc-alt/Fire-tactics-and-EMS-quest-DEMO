using UnityEngine;
using UnityEngine.Rendering;

namespace EMS.Training
{
    internal sealed class StationComfortVignette
    {
        readonly Material material;
        readonly MeshRenderer surface;
        readonly Transform transform;
        float opacity;

        public StationComfortVignette(Camera camera)
        {
            var shader=Resources.Load<Shader>("StationComfortVignette");
            material=new Material(shader){name="Station movement comfort"};
            var quad=GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name="Station movement comfort";
            quad.layer=camera.gameObject.layer;
            transform=quad.transform;
            transform.SetParent(camera.transform,false);
            transform.localPosition=Vector3.forward*Mathf.Max(.3f,camera.nearClipPlane+.1f);
            var collision=quad.GetComponent<Collider>();
            collision.enabled=false;
            Object.Destroy(collision);
            surface=quad.GetComponent<MeshRenderer>();
            surface.sharedMaterial=material;
            surface.shadowCastingMode=ShadowCastingMode.Off;
            surface.receiveShadows=false;
            surface.allowOcclusionWhenDynamic=false;
            surface.enabled=false;
        }

        public void Set(float strength, float dt, float fadeSeconds)
        {
            opacity=Mathf.MoveTowards(opacity,strength,dt/fadeSeconds);
            surface.enabled=opacity>0;
            if(surface.enabled)material.SetFloat("_Strength",opacity);
        }

        public void Hide()
        {
            opacity=0;
            surface.enabled=false;
        }

        public void Dispose()
        {
            if(transform)Object.Destroy(transform.gameObject);
            if(material)Object.Destroy(material);
        }
    }
}
