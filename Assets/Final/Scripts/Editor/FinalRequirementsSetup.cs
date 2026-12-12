using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.MeshOperations;
using FinalProject.Animation;
using FinalProject.Environment;
using Object=UnityEngine.Object;

namespace FinalProject.EditorTools
{
 public static class FinalRequirementsSetup
 {
  const string Root="Assets/Final", Meshes=Root+"/Meshes/NewProps", Mats=Root+"/Materials/NewProps", Tex=Root+"/Textures/NewProps";
  static GameObject Find(string name)=>SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Transform>(true)).First(x=>x.name==name).gameObject;
  static T Component<T>(GameObject go) where T:Component {var t=go.GetComponent<T>();return t?t:go.AddComponent<T>();}
  public static Mesh SaveMesh(Mesh mesh,string path){var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old){EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);EditorUtility.SetDirty(old);return old;}AssetDatabase.CreateAsset(mesh,path);return mesh;}
  [MenuItem("Final/Requirements/Apply Final Requirements")]
  public static void Apply()
  {
   if(EditorApplication.isPlaying||SceneManager.GetActiveScene().path!=Root+"/Final_Landscape.unity")throw new InvalidOperationException("Open Final_Landscape in Edit mode.");
   Lighting();Camera();TeaTin();Frame();Post();Labels();
   AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
   Debug.Log("Final requirements saved: rim light, curve camera, UV tin, ProBuilder frame, grading and S30 labels.");
  }
  static void Lighting()
  {
   string path=Root+"/Materials/CharacterLighting/Mat_Chiikawa_White_RimLight.mat";
   var source=AssetDatabase.LoadAssetAtPath<Material>(Root+"/Materials/CharacterLighting/Mat_Chiikawa_White_SoftLight.mat");
   var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat){mat=new Material(source);AssetDatabase.CreateAsset(mat,path);}
   mat.shader=Shader.Find("Final/Chiikawa Soft Rim Blinn Phong");if(!mat.shader||ShaderUtil.ShaderHasError(mat.shader))throw new Exception("Rim shader error");EditorUtility.SetDirty(mat);
   foreach(var r in Find("Chiikawa").GetComponentsInChildren<MeshRenderer>())
   {var list=r.sharedMaterials;for(int i=0;i<list.Length;i++)if(list[i]&&(list[i].name.Contains("Chiikawa_White")))list[i]=mat;r.sharedMaterials=list;PrefabUtility.RecordPrefabInstancePropertyModifications(r);}
  }
  static void Camera()
  {
   var go=Find("Final_OverviewCamera");var cam=go.GetComponent<Camera>();
   foreach(string n in new[]{"Final_OverviewCamera","Final_WaitingCamera","Final_ChiikawaCamera"}){var g=Find(n);g.GetComponent<Camera>().enabled=g==go;g.tag=g==go?"MainCamera":"Untagged";var a=g.GetComponent<AudioListener>();if(a)a.enabled=g==go;}
   var follow=Component<FinalJourneyCamera>(go);follow.journey=Object.FindFirstObjectByType<FinalReturnJourney>();follow.chiikawa=Find("Chiikawa").transform;follow.ResetPath();
   Component<UniversalAdditionalCameraData>(go).renderPostProcessing=true;
  }
  static Texture2D Texture(string name,int kind)
  {
   const int n=256;var t=new Texture2D(n,n,TextureFormat.RGBA32,false,kind!=0);var pixels=new Color[n*n];
   for(int y=0;y<n;y++)for(int x=0;x<n;x++)
   {
    float u=(float)x/(n-1),v=(float)y/(n-1);float phase=u*8;float dx=(phase-Mathf.Floor(phase)-.5f)*2,dy=(v-.43f)*7;
    float r=Mathf.Sqrt(dx*dx+dy*dy),a=Mathf.Atan2(dy,dx);bool petal=r<.30f+.07f*Mathf.Cos(5*a),center=r<.095f;
    Color c=new Color(.91f,.86f,.70f);if(v>.80f||v<.055f)c=new Color(.46f,.59f,.43f);
    if(petal)c=new Color(.86f,.62f,.58f);if(center)c=new Color(.93f,.76f,.40f);
    if(kind==1){float nx=.025f*Mathf.Sin(u*64*Mathf.PI),ny=.02f*Mathf.Sin(v*32*Mathf.PI);c=new Color(.5f+nx,.5f+ny,1);}
    if(kind==2){float oc=1-.20f*Mathf.Exp(-Mathf.Pow((v-.82f)/.025f,2))-.1f*Mathf.Exp(-Mathf.Pow((v-.04f)/.018f,2));c=new Color(oc,oc,oc);}
    pixels[y*n+x]=c;
   }
   t.SetPixels(pixels);t.Apply();string path=Tex+"/"+name+".png";File.WriteAllBytes(path,t.EncodeToPNG());Object.DestroyImmediate(t);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
   var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.textureType=kind==1?TextureImporterType.NormalMap:TextureImporterType.Default;imp.sRGBTexture=kind==0;imp.wrapMode=TextureWrapMode.Repeat;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.SaveAndReimport();return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
  }
  static void TeaTin()
  {
   var parent=Find("Final_NewProps").transform;var child=parent.Find("TeaTin_UVSplit");var go=child?child.gameObject:new GameObject("TeaTin_UVSplit");go.transform.SetParent(parent,false);go.transform.position=new Vector3(5.52f,1.119f,.64f);
   var geometry=Component<FinalTeaTinGeometry>(go);geometry.sides=8;Component<MeshFilter>(go).sharedMesh=SaveMesh(FinalTeaTinGeometry.Create(8,geometry.radius,geometry.height),Meshes+"/Final_TeaTin.asset");
   string path=Mats+"/TeaTin_MappedCeramic.mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(!mat){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
   mat.SetColor("_BaseColor",Color.white);mat.SetTexture("_BaseMap",Texture("TeaTin_BaseMap",0));mat.SetTexture("_BumpMap",Texture("TeaTin_NormalMap",1));mat.SetTexture("_OcclusionMap",Texture("TeaTin_OcclusionMap",2));mat.EnableKeyword("_NORMALMAP");mat.EnableKeyword("_OCCLUSIONMAP");mat.SetFloat("_BumpScale",.35f);mat.SetFloat("_Smoothness",.25f);EditorUtility.SetDirty(mat);Component<MeshRenderer>(go).sharedMaterial=mat;
   PrefabUtility.SaveAsPrefabAssetAndConnect(go,Root+"/Prefabs/NewProps/Final_TeaTin.prefab",InteractionMode.AutomatedAction);
  }
  static void Frame()
  {
   var frame=Find("Picture_TwoFriendsAndFlower");if(PrefabUtility.IsPartOfPrefabInstance(frame))PrefabUtility.UnpackPrefabInstance(frame,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
   foreach(string name in new[]{"Frame_Top","Frame_Bottom","Frame_Left","Frame_Right"})
   {
    var old=frame.transform.Find(name);if(old.GetComponent<ProBuilderMesh>())continue;
    Vector3 pos=old.localPosition,size=old.localScale;var rot=old.localRotation;var mat=old.GetComponent<MeshRenderer>().sharedMaterial;
    var pb=ShapeGenerator.GenerateCube(PivotLocation.Center,size);pb.name=name;pb.transform.SetParent(frame.transform,false);pb.transform.localPosition=pos;pb.transform.localRotation=rot;
    var front=pb.faces.OrderBy(f=>f.distinctIndexes.Average(i=>pb.positions[i].z)).First();
    pb.Extrude(new[]{front},ExtrudeMethod.IndividualFaces,.012f);pb.ToMesh();pb.Refresh();
    var filter=pb.GetComponent<MeshFilter>();var copy=Object.Instantiate(filter.sharedMesh);copy.name="Final_ProBuilder_"+name;filter.sharedMesh=SaveMesh(copy,Meshes+"/"+copy.name+".asset");
    var serialized=new SerializedObject(pb);serialized.FindProperty("m_Mesh").objectReferenceValue=filter.sharedMesh;serialized.ApplyModifiedPropertiesWithoutUndo();pb.preserveMeshAssetOnDestroy=true;
    pb.GetComponent<MeshRenderer>().sharedMaterial=mat;var collider=pb.GetComponent<Collider>();if(collider)Object.DestroyImmediate(collider);Object.DestroyImmediate(old.gameObject);
   }
   PrefabUtility.SaveAsPrefabAssetAndConnect(frame,Root+"/Prefabs/NewProps/Final_FriendPicture.prefab",InteractionMode.AutomatedAction);
  }
  static void Post()
  {
   const string path=Root+"/Settings/Final_WarmGrading.asset";var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);if(!profile){profile=ScriptableObject.CreateInstance<VolumeProfile>();AssetDatabase.CreateAsset(profile,path);}
   if(!profile.TryGet<WhiteBalance>(out var wb)){wb=profile.Add<WhiteBalance>(true);AssetDatabase.AddObjectToAsset(wb,profile);}wb.temperature.Override(7f);wb.tint.Override(0);
   if(!profile.TryGet<ColorAdjustments>(out var ca)){ca=profile.Add<ColorAdjustments>(true);AssetDatabase.AddObjectToAsset(ca,profile);}ca.postExposure.Override(.02f);ca.contrast.Override(3);ca.saturation.Override(-2);
   var parent=Find("Final_NewProps").transform;var child=parent.Find("Final_WarmColorGrading");var go=child?child.gameObject:new GameObject("Final_WarmColorGrading");go.transform.SetParent(parent,false);var v=Component<Volume>(go);v.isGlobal=true;v.priority=10;v.sharedProfile=profile;EditorUtility.SetDirty(profile);
   foreach(string n in new[]{"Final_OverviewCamera","Final_WaitingCamera","Final_ChiikawaCamera"})Component<UniversalAdditionalCameraData>(Find(n)).renderPostProcessing=true;
  }
  static void Label(string name,string caption,Vector3 offset,string anchor=null)
  {var go=Find(name);var label=Component<FinalLabel>(go);var so=new SerializedObject(label);so.FindProperty("label").stringValue=caption;so.FindProperty("offset").vector3Value=offset;so.FindProperty("anchor").objectReferenceValue=anchor==null?null:Find(anchor).transform;so.ApplyModifiedPropertiesWithoutUndo();PrefabUtility.RecordPrefabInstancePropertyModifications(label);}
  [MenuItem("Final/Requirements/Update Assessment Labels Only")]
  public static void Labels()
  {
   if(EditorApplication.isPlaying||SceneManager.GetActiveScene().path!=Root+"/Final_Landscape.unity")return;
   Label("Final_Rock","[중간] ① 반복문 메시: 불규칙한 돌\n[중간] ④ 변환: 돌의 이동과 회전",new Vector3(-.4f,1.5f,0));
   Label("Flower_1","[중간] 추가 요소: 꽃",new Vector3(-.3f,.9f,0));
   Label("Chiikawa","[기말] ⑤ 조명 1: Blinn–Phong + 림",new Vector3(0,1.40f,0));
   Label("Hachiware","[기말] ⑤ 조명 2: Half-Lambert + Blinn–Phong",new Vector3(0,1.40f,0));
   Label("TeaTin_UVSplit","[기말] 코드 메시: UV·정점 분할 차 보관통",new Vector3(1.5f,1.1f,0));
   // S26 지정 사물 조건에 맞춘 주전자가 ProBuilder 평가 대상이다. 액자는 장식으로 유지한다.
   var pictureLabel=Find("Picture_TwoFriendsAndFlower").GetComponent<FinalLabel>();if(pictureLabel)Object.DestroyImmediate(pictureLabel);
   var teapot=Find("Final_NewProps").transform.Find("TeaPot_ProBuilder");
   if(teapot)Label("TeaPot_ProBuilder","[기말] ProBuilder 메시: 네 도구로 만든 주전자",new Vector3(0,.45f,-.4f));
   Label("TeaCups_Pair","[기말] ⑥ 곡면 메시: bilinear patch 찻잔",new Vector3(5.5f,1.00f,-.25f));
   Label("Small_Puddle_Decal","[기말] 심화: 데칼 — 작은 물웅덩이",new Vector3(0,.24f,-.35f));
   Label("Puddle_BakedEnvironmentProbe","[기말] 심화: 반사 — 꽃과 정자의 반사",new Vector3(0,.04f,-.65f),"Small_Puddle_Decal");
   var prior=Find("Final_NewProps").GetComponent<FinalLabel>();if(prior)Object.DestroyImmediate(prior);
   Label("Final_OverviewCamera","[기말] ⑥ 카메라 경로: 베지어 동행 카메라",new Vector3(.8f,3.4f,0),"Final_NewProps");
   Label("Final_WarmColorGrading","[기말] 심화: 포스트프로세싱 — 따뜻한 색 보정",new Vector3(.8f,3.15f,0),"Final_NewProps");
   FinalLabel.SetVisible(true);EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
  }
 }
 [CustomEditor(typeof(FinalTeaTinGeometry))]
 public class FinalTeaTinInspector:Editor
 {
  public override void OnInspectorGUI(){EditorGUI.BeginChangeCheck();DrawDefaultInspector();if(EditorGUI.EndChangeCheck()){
   var t=(FinalTeaTinGeometry)target;var f=t.GetComponent<MeshFilter>();var mesh=FinalTeaTinGeometry.Create(t.sides,t.radius,t.height);
   string path=AssetDatabase.GetAssetPath(f.sharedMesh);if(string.IsNullOrEmpty(path)){Object.DestroyImmediate(mesh);return;}
   Undo.RecordObject(f.sharedMesh,"Change tea tin sides");f.sharedMesh=FinalRequirementsSetup.SaveMesh(mesh,path);EditorUtility.SetDirty(t);AssetDatabase.SaveAssets();
  }}
 }
}
