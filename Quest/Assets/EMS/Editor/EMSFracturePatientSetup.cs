using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using EMS.Training;
using Object=UnityEngine.Object;

public static class EMSFracturePatientSetup
{
    public const string Folder="Assets/EMS/Art/FracturePatient";
    public const string Scene="Assets/EMS/Scenes/EMS_Quest_Training.unity";
    static readonly Dictionary<string,string> joints=new Dictionary<string,string>{
        {"Hips","spine05"},{"Spine","spine04"},{"Spine1","spine03"},{"Spine2","spine02"},
        {"Neck","neck03"},{"Neck1","neck02"},{"Neck2","neck01"},{"Head","head"}};
    static string JointName(string name)
    {
        if(joints.TryGetValue(name,out var key))return key;
        foreach(string side in new[]{"Left","Right"}){
            if(!name.StartsWith(side,StringComparison.Ordinal))continue;
            string end=side=="Left"?".L":".R",n=name.Substring(side.Length);
            switch(n){
                case "Eye":return "Eyeball pivot"+end;
                case "Shoulder":return "clavicle"+end;
                case "Arm":return "upperarm01"+end;
                case "ForeArm":return "lowerarm01"+end;
                case "ForeArm1":return "lowerarm02"+end;
                case "Hand":return "wrist"+end;
                case "UpLeg":return "upperleg01"+end;
                case "Leg":return "lowerleg01"+end;
                case "Foot":return "foot"+end;
            }
            var digits=new[]{"Thumb","Index","Middle","Ring","Pinky"};
            for(int i=0;i<digits.Length;i++){
                string prefix="Hand"+digits[i];
                if(n.StartsWith(prefix))return "finger"+(i+1)+"-"+n.Substring(prefix.Length)+end;
            }
        }
        return name;
    }
    static Material Surface(string name,string colorMap,string normal,Color tint,float smooth,bool cut=false,bool blend=false)
    {
        string path=Folder+"/Materials/"+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
        Texture2D Tex(string file){
            var t=AssetDatabase.LoadAssetAtPath<Texture2D>(Folder+"/Textures/"+file);
            if(!t)throw new InvalidOperationException("Missing patient texture "+file);return t;}
        if(name=="outfit_top"){
            mat.shader=Shader.Find("EMS/PatientCotton");mat.SetTexture("_BaseMap",Tex(colorMap));
            mat.SetTexture("_BumpMap",Tex(normal));EditorUtility.SetDirty(mat);return mat;
        }
        if(blend){
            mat.shader=Shader.Find("EMS/PatientBloodFilm");
            mat.SetTexture("_BaseMap",colorMap==null?Texture2D.whiteTexture:Tex(colorMap));
            mat.SetFloat("_Opacity",name=="Floor spill"?.94f:name=="Thigh pool"?.78f:.86f);
            mat.renderQueue=name=="Floor spill"?2998:name=="Thigh pool"?3000:3001;
            EditorUtility.SetDirty(mat);return mat;
        }
        mat.SetColor("_BaseColor",tint);mat.SetTexture("_BaseMap",colorMap==null?null:Tex(colorMap));
        mat.SetFloat("_Smoothness",smooth);mat.SetFloat("_Metallic",0);
        if(normal!=null){mat.SetTexture("_BumpMap",Tex(normal));mat.EnableKeyword("_NORMALMAP");mat.SetFloat("_BumpScale",.68f);}
        mat.SetFloat("_AlphaClip",cut?1:0);mat.SetFloat("_Cutoff",.32f);
        if(cut)mat.EnableKeyword("_ALPHATEST_ON");else mat.DisableKeyword("_ALPHATEST_ON");
        mat.SetFloat("_Surface",blend?1:0);mat.SetFloat("_ZWrite",blend?0:1);
        mat.SetFloat("_SrcBlend",blend?(int)BlendMode.SrcAlpha:(int)BlendMode.One);mat.SetFloat("_DstBlend",blend?(int)BlendMode.OneMinusSrcAlpha:(int)BlendMode.Zero);
        if(blend)mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");else mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetFloat("_Cull",(int)CullMode.Off);
        mat.SetOverrideTag("RenderType",blend?"Transparent":cut?"TransparentCutout":"Opaque");
        mat.renderQueue=blend?3000:cut?2450:2000;
        EditorUtility.SetDirty(mat);return mat;
    }
    static void Materials(SkinnedMeshRenderer r)
    {
        string color=null,normal=null;Color tint=Color.white;float smooth=.29f;bool cut=false,blend=false;
        Color32 R(byte a,byte b,byte c)=>new Color32(a,b,c,255);
        switch(r.name){
            case "AvatarHead":color="AvatarHeadMale_Color_1K.jpg";normal="AvatarHeadMale_Normal1_1K.jpg";break;
            case "AvatarBody":color="AvatarBodyMale_Color_1K.jpg";normal="AvatarBodyMale_Normal1_1K.jpg";break;
            case "AvatarLeftCornea":case "AvatarRightCornea":color=r.name+"_Color_512.jpg";smooth=.69f;break;
            case "AvatarLeftEyeball":case "AvatarRightEyeball":color="AvatarEyes_Color_512.jpg";smooth=.56f;break;
            case "AvatarTeethLower":case "AvatarTeethUpper":color="AvatarTeeth_Color_1K.jpg";break;
            case "AvatarEyelashes":tint=R(46,31,25);break;
            case "haircut":color="HairCard1_Color_1K.png";normal="HairCard1_Normal_1K.jpg";cut=true;break;
            case "outfit_top":color="Blue cotton shirt.png";normal="KARI_Normal_1K.jpg";smooth=.13f;break;
            case "outfit_bottom":color="Injured denim.png";normal="jeans_AZAT_Normal_1K.jpg";smooth=.14f;break;
            case "outfit_shoes":color="sneakers_SEVAN_Color_1K.jpg";normal="SEVAN_Normal_1K.jpg";break;
            case "Thigh pool":color="Irregular blood film.png";smooth=.57f;blend=true;break;
            case "Liquid paths from wound to outer denim":blend=true;break;
            case "Nail plates":
            case "Exposed femoral fragment":{
                var slots=r.sharedMaterials;
                for(int j=0;j<slots.Length;j++){
                    var n=slots[j].name;
                    Color col=n.Contains("Nail bed")?R(188,141,124):n.Contains("Nail free")?R(203,180,159):
                        n.Contains("Cortical")?R(178,151,118):n.Contains("Broken cortex")?R(189,162,126):n.Contains("Marrow")?R(102,44,43):R(95,32,36);
                    slots[j]=Surface(n,null,null,col,n.Contains("cortex")?.31f:.42f);
                }
                r.sharedMaterials=slots;return;
            }
            default:tint=r.name.Contains("fibres")?R(87,57,54):r.name.Contains("subcutaneous")?R(137,71,53):r.name.Contains("fascial")?R(143,81,70):R(103,33,40);
                smooth=r.name.Contains("Liquid")?.58f:.39f;break;
        }
        r.sharedMaterial=Surface(r.name,color,normal,tint,smooth,cut,blend);
    }
    static Transform Marker(string name,Transform parent,Vector3 point,Quaternion rot){
        var t=new GameObject(name).transform;t.SetParent(parent,true);t.SetPositionAndRotation(point,rot);return t;}
    static IEnumerable<Vector3> Points(SkinnedMeshRenderer r){
        var b=new Mesh();r.BakeMesh(b);var v=b.vertices;Object.DestroyImmediate(b);
        return v.Select(p=>r.transform.TransformPoint(p));
    }
    public static void Install()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Exit Play Mode before authoring.");
        EditorSceneManager.OpenScene(Scene);
        var c=Object.FindAnyObjectByType<EMSTrainingController>();var patient=c.patient;
        Directory.CreateDirectory(Folder+"/Materials");Directory.CreateDirectory(Folder+"/Animations");
        var importer=(ModelImporter)AssetImporter.GetAtPath(Folder+"/Patient.fbx");
        importer.isReadable=true;importer.optimizeGameObjects=false;importer.importAnimation=false;importer.importBlendShapes=true;
        importer.animationType=ModelImporterAnimationType.Generic;importer.preserveHierarchy=true;
        importer.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;importer.SaveAndReimport();
        foreach(var file in Directory.GetFiles(Folder+"/Textures").Where(p=>!p.EndsWith(".meta"))){
            var ti=(TextureImporter)AssetImporter.GetAtPath(file.Replace('\\','/'));
            ti.textureType=file.Contains("Normal")?TextureImporterType.NormalMap:TextureImporterType.Default;
            ti.mipmapEnabled=true;ti.alphaIsTransparency=file.EndsWith(".png")&&!file.Contains("denim")&&!file.Contains("cotton");
            ti.wrapMode=TextureWrapMode.Clamp;ti.maxTextureSize=file.Contains("denim")?2048:1024;ti.SaveAndReimport();
        }
        var motion=patient.GetComponent<EMSPatientRigMotion>();
        motion.Bind(null);c.wound.SetParent(patient,true);
        var old=patient.Find(EMSRigSetup.ModelName);if(old)Object.DestroyImmediate(old.gameObject);
        var stain=patient.Find("Floor blood deposit");if(stain)Object.DestroyImmediate(stain.gameObject);
        var go=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Folder+"/Patient.fbx"),patient);
        var root=go.transform;go.name=EMSRigSetup.ModelName;root.localPosition=Vector3.zero;root.localRotation=Quaternion.identity;
        foreach(var t in root.GetComponentsInChildren<Transform>())t.name=JointName(t.name);
        var transformList=root.GetComponentsInChildren<Transform>();Transform Bone(string n)=>transformList.First(t=>t.name==n);
        var head=Bone("head");var feet=(Bone("foot.R").position+Bone("foot.L").position)*.5f;
        var longitudinal=Vector3.ProjectOnPlane(head.position-feet,patient.up).normalized;
        root.rotation=Quaternion.FromToRotation(longitudinal,patient.forward)*root.rotation;
        var skins=root.GetComponentsInChildren<SkinnedMeshRenderer>();if(skins.Length<21)throw new Exception("Incomplete patient import: "+skins.Length);
        var measured=new Bounds(patient.InverseTransformPoint(head.position),Vector3.zero);
        foreach(var skin in skins)foreach(var p in Points(skin))measured.Encapsulate(patient.InverseTransformPoint(p));
        if(measured.size.z<1.5f||measured.size.z>2.1f)throw new Exception("Unexpected patient metre scale "+measured);
        root.localPosition-=new Vector3(measured.center.x,measured.min.y-.001f,measured.center.z);
        foreach(var skin in skins){
            Materials(skin);skin.quality=SkinQuality.Bone4;
            // Unity bounds are relative to the renderer's root bone.
            var relative=skin.rootBone?skin.rootBone:skin.transform;var bounds=new Bounds(relative.InverseTransformPoint(head.position),Vector3.zero);
            foreach(var p in Points(skin))bounds.Encapsulate(relative.InverseTransformPoint(p));
            bounds.Expand(1.1f);skin.localBounds=bounds;
        }
        foreach(string side in new[]{".L",".R"}){
            var a=Bone("upperarm01"+side);var e=Bone("lowerarm01"+side);
            var mid=Marker("upperarm02"+side,a,Vector3.Lerp(a.position,e.position,.25f),a.rotation);
            Marker("Cuff axis",mid,e.position,e.rotation);
            var eye=Bone("Eyeball pivot"+side);
            Marker("eye"+side,eye,eye.position,Quaternion.LookRotation(patient.forward,patient.up));
        }
        Marker("spine01",Bone("spine02"),Vector3.Lerp(Bone("spine02").position,Bone("neck03").position,.72f),Bone("spine02").rotation);
        var eyeMid=(Bone("Eyeball pivot.L").position+Bone("Eyeball pivot.R").position)*.5f;
        Marker("Oxygen mask seat",head,eyeMid-patient.forward*.045f+patient.up*.013f,Quaternion.LookRotation(patient.forward,patient.up));
        var shirt=skins.First(r=>r.name=="outfit_top");
        var guess=Bone("spine02").position-patient.right*.055f+patient.forward*.034f;
        var chest=Points(shirt).Where(p=>Vector3.ProjectOnPlane(p-guess,patient.up).magnitude<.03f).OrderByDescending(p=>Vector3.Dot(p,patient.up)).First();
        Marker("Chestpiece contact",Bone("spine02"),chest+patient.up*.003f,patient.rotation);
        var film=skins.First(r=>r.name=="Thigh pool");var ww=Points(film).ToArray();var center=ww.Aggregate(Vector3.zero,(a,b)=>a+b)/ww.Length;
        c.wound.SetParent(Bone("upperleg01.L"),true);c.wound.SetPositionAndRotation(center,patient.rotation);
        var previousSeat=c.wound.Find("Dressing seat");if(previousSeat)Object.DestroyImmediate(previousSeat.gameObject);
        Marker("Dressing seat",c.wound,center-patient.forward*.050f+patient.up*.010f,patient.rotation);
        foreach(var r in c.wound.GetComponentsInChildren<Renderer>(true))r.enabled=false;
        var floor=GameObject.CreatePrimitive(PrimitiveType.Quad);Object.DestroyImmediate(floor.GetComponent<Collider>());
        floor.name="Floor blood deposit";floor.transform.SetParent(patient,false);
        var loc=patient.InverseTransformPoint(center);floor.transform.localPosition=new Vector3(loc.x+.075f,.002f,loc.z);
        floor.transform.localRotation=Quaternion.Euler(90,0,0);floor.transform.localScale=new Vector3(.66f,.66f,1);
        floor.GetComponent<Renderer>().sharedMaterial=Surface("Floor spill","Floor spill.png",null,Color.white,.54f,false,true);
        c.patientSurface=null;
        motion.Bind(root);EMSClipAuthoring.Build(c,Folder+"/Animations",false);
        EditorUtility.SetDirty(c);EditorSceneManager.MarkSceneDirty(c.gameObject.scene);EditorSceneManager.SaveScene(c.gameObject.scene);
        AssetDatabase.SaveAssets();
        Debug.Log("Installed fracture patient: "+skins.Length+" skinned renderers, bounds "+measured+"; hip L "+patient.InverseTransformPoint(Bone("upperleg01.L").position)+"; wound "+loc);
    }
}
