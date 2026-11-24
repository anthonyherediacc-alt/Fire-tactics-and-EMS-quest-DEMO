using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using EMS.Training;

public static class EMSPatientVisualSetup
{
    const string TextureFolder="Assets/EMS/Models/TeamPatient/Textures/";
    public static void Apply(EMSTrainingController controller)
    {
        foreach(string guid in AssetDatabase.FindAssets("t:Texture2D",new[]{TextureFolder.TrimEnd('/')}))
        {
            string path=AssetDatabase.GUIDToAssetPath(guid);
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType=path.Contains("_normal")?TextureImporterType.NormalMap:TextureImporterType.Default;
            importer.sRGBTexture=!path.Contains("_normal")&&!path.Contains("_ao");
            importer.mipmapEnabled=true;importer.maxTextureSize=2048;importer.alphaIsTransparency=path.Contains("eyebrow")||path.Contains("short01")||path.Contains("brown_eye");
            importer.textureCompression=TextureImporterCompression.Compressed;importer.SaveAndReimport();
        }
        var root=controller.patient.Find(EMSRigSetup.ModelName);
        foreach(var r in root.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            string diffuse=null,normal=null,ao=null;float cutoff=0;
            if(r.name=="Human")diffuse="middleage_lightskinned_male_diffuse.png";
            else if(r.name.Contains("casualsuit")){diffuse="male_casualsuit01_diffuse.png";normal="male_casualsuit01_normal.png";ao="male_casualsuit01_ao.png";}
            else if(r.name.Contains("high-poly")){diffuse="brown_eye.png";cutoff=.05f;}
            else if(r.name.Contains("eyebrow")){diffuse="eyebrow001.png";cutoff=.35f;}
            else if(r.name.Contains("short01")){diffuse="short01_diffuse.png";cutoff=.35f;}
            else if(r.name.Contains("shoes02"))diffuse="shoes02_diffuse.png";
            else if(r.name.Contains("teeth"))diffuse="teeth.png";
            else if(r.name.Contains("tongue"))diffuse="tongue01_diffuse.png";
            if(diffuse==null)continue;
            foreach(var mat in r.sharedMaterials)
            {
                mat.shader=Shader.Find("EMS/PatientSurface");
                mat.SetTexture("_BaseMap",Texture(diffuse));mat.SetColor("_BaseColor",Color.white);
                mat.SetTexture("_NormalMap",normal==null?null:Texture(normal));mat.SetFloat("_NormalStrength",normal==null?0:.7f);
                mat.SetTexture("_OcclusionMap",ao==null?Texture2D.whiteTexture:Texture(ao));mat.SetFloat("_Cutoff",cutoff);
                mat.SetFloat("_Smoothness",r.name.Contains("high-poly")?.65f:r.name=="Human"?.28f:.12f);
                mat.SetFloat("_Clothing",r.name.Contains("casualsuit")?1:0);mat.SetFloat("_Skin",r.name=="Human"?1:0);
                EditorUtility.SetDirty(mat);
            }
        }
        var sourceObject=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/EMS/Models/TeamPatient/FacialReference/TeamPatient_FacialReference.glb");
        var source=sourceObject.GetComponentsInChildren<SkinnedMeshRenderer>().First(r=>r.name=="Human").sharedMesh;
        var body=root.GetComponentsInChildren<SkinnedMeshRenderer>().First(r=>r.name=="Human");var destination=body.sharedMesh;
        if(source.vertexCount!=destination.vertexCount || source.vertices.Zip(destination.vertices,(a,b)=>(a-b).sqrMagnitude).Max()>1e-10f)
            throw new Exception("Facial target topology does not match the existing patient; no shapes applied.");
        // Rebuild eyelids so re-running setup also applies corrected reference exports.
        var retained=new System.Collections.Generic.List<(string name,float weight,Vector3[] v,Vector3[] n,Vector3[] t)>();
        for(int shape=0;shape<destination.blendShapeCount;shape++)
        {
            string name=destination.GetBlendShapeName(shape);if(name=="eyeBlinkLeft"||name=="eyeBlinkRight")continue;
            for(int frame=0;frame<destination.GetBlendShapeFrameCount(shape);frame++)
            {
                var v=new Vector3[destination.vertexCount];var n=new Vector3[v.Length];var t=new Vector3[v.Length];
                destination.GetBlendShapeFrameVertices(shape,frame,v,n,t);
                retained.Add((name,destination.GetBlendShapeFrameWeight(shape,frame),v,n,t));
            }
        }
        destination.ClearBlendShapes();
        foreach(var shape in retained)destination.AddBlendShapeFrame(shape.name,shape.weight,shape.v,shape.n,shape.t);
        foreach(string name in new[]{"eyeBlinkLeft","eyeBlinkRight"})
        {
            var v=new Vector3[source.vertexCount];var n=new Vector3[v.Length];var t=new Vector3[v.Length];
            source.GetBlendShapeFrameVertices(source.GetBlendShapeIndex(name),0,v,n,t);
            if(v.Max(delta=>delta.magnitude)>.02f)throw new Exception("Eyelid target exceeds the patient meter scale: "+name);
            destination.AddBlendShapeFrame(name,100,v,n,t);
        }
        if(destination.tangents.Length!=destination.vertexCount)destination.RecalculateTangents();
        EditorUtility.SetDirty(destination);
        var profile=controller.patient.GetComponent<EMSPatientPresentation>().profile;
        profile.artworkStatus="Recovered original MakeHuman CC0 skin, clothing, hair and eye textures; published CC0 eyelid targets. Authored movement and clinical cues require review.";
        EditorUtility.SetDirty(profile);
    }
    static Texture2D Texture(string name)
    {var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder+name);if(!texture)throw new Exception("Missing patient texture: "+name);return texture;}
}
