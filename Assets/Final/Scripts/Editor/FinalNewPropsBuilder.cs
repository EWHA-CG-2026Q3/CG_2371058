using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.SceneManagement;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using UnityEngine.Splines;using Unity.Mathematics;using FinalProject.Environment;using Object=UnityEngine.Object;
namespace FinalProject.EditorTools
{
    public static class FinalNewPropsBuilder
    {
        const string Root="Assets/Final",Meshes=Root+"/Meshes/NewProps",Mats=Root+"/Materials/NewProps",Prefabs=Root+"/Prefabs/NewProps",Textures=Root+"/Textures/NewProps";
        static GameObject Find(string name)=>SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Transform>(true)).FirstOrDefault(x=>x.name==name)?.gameObject;
        static void Folder(string path){if(AssetDatabase.IsValidFolder(path))return;int i=path.LastIndexOf('/');Folder(path.Substring(0,i));AssetDatabase.CreateFolder(path.Substring(0,i),path.Substring(i+1));}
        static Material Mat(string name,Color color,float smooth=.25f,bool unlit=false){string path=Mats+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);if(!m){m=new Material(Shader.Find(unlit?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}m.SetColor("_BaseColor",color);if(!unlit)m.SetFloat("_Smoothness",smooth);EditorUtility.SetDirty(m);return m;}
        static Mesh MeshAsset(Mesh mesh){string p=Meshes+"/"+mesh.name+".asset";var old=AssetDatabase.LoadAssetAtPath<Mesh>(p);if(old){EditorUtility.CopySerialized(mesh,old);Object.DestroyImmediate(mesh);EditorUtility.SetDirty(old);return old;}AssetDatabase.CreateAsset(mesh,p);return mesh;}
        static GameObject MeshPart(Transform parent,string name,Mesh mesh,Material mat){var g=new GameObject(name);g.transform.SetParent(parent,false);g.AddComponent<MeshFilter>().sharedMesh=mesh;g.AddComponent<MeshRenderer>().sharedMaterial=mat;return g;}
        static void Box(Transform parent,string name,Vector3 pos,Vector3 scale,Material mat){var g=GameObject.CreatePrimitive(PrimitiveType.Cube);g.name=name;g.transform.SetParent(parent,false);g.transform.localPosition=pos;g.transform.localScale=scale;g.GetComponent<MeshRenderer>().sharedMaterial=mat;Object.DestroyImmediate(g.GetComponent<Collider>());}
        [MenuItem("Final/New Props/1. Build Cups Puddle Picture")]
        public static void Build()
        {
            var scene=SceneManager.GetActiveScene();if(EditorApplication.isPlaying||scene.path!=Root+"/Final_Landscape.unity")throw new InvalidOperationException("Final_Landscape 편집 상태에서 실행하세요.");
            foreach(string p in new[]{Meshes,Mats,Prefabs,Textures,Root+"/Settings"})Folder(p);
            var prior=Find("Final_NewProps");if(prior)Undo.DestroyObjectImmediate(prior);
            var root=new GameObject("Final_NewProps");Undo.RegisterCreatedObjectUndo(root,"Final 새 소품");
            var cups=new GameObject("TeaCups_Pair");cups.transform.SetParent(root.transform,false);
            var cupMesh=MeshAsset(FinalCupGeometry.Create());var cream=Mat("Cup_Cream",new Color(.96f,.91f,.79f),.28f);
            CreateCup(cups.transform,"Cup_Hachiware_Blue",new Vector3(5.20f,1.119f,.65f),180,cupMesh,cream,Mat("Handle_PastelBlue",new Color(.64f,.79f,.85f)));
            CreateCup(cups.transform,"Cup_Chiikawa_Pink",new Vector3(5.83f,1.119f,.65f),0,cupMesh,cream,Mat("Handle_PastelPink",new Color(.92f,.72f,.75f)));
            PrefabUtility.SaveAsPrefabAssetAndConnect(cups,Prefabs+"/Final_TeaCups.prefab",InteractionMode.AutomatedAction);
            CreatePicture(root.transform);
            CreatePuddle(root.transform);
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            Debug.Log("Final 찻잔 두 개, 데칼 물웅덩이와 Bake 반사, 삼각형 래스터 액자 저장 완료.");
        }
        static void CreateCup(Transform parent,string name,Vector3 position,float yaw,Mesh mesh,Material ceramic,Material accent)
        {
            var cup=new GameObject(name);cup.transform.SetParent(parent,false);cup.transform.SetPositionAndRotation(position,Quaternion.Euler(0,yaw,0));MeshPart(cup.transform,"BilinearPatch_CupShell",mesh,ceramic);
            var handle=new GameObject("SplineExtrude_Handle");handle.transform.SetParent(cup.transform,false);
            var spline=handle.AddComponent<SplineContainer>();spline.Splines=new[]{new Spline(new float3[]{new float3(.104f,.137f,0),new float3(.163f,.143f,0),new float3(.185f,.100f,0),new float3(.159f,.057f,0),new float3(.095f,.055f,0)},TangentMode.AutoSmooth,false)};
            var extrude=handle.AddComponent<SplineExtrude>();extrude.Container=spline;extrude.Radius=.014f;extrude.Sides=10;extrude.SegmentsPerUnit=120;extrude.Capped=true;extrude.RebuildOnSplineChange=false;
            var so=new SerializedObject(extrude);so.FindProperty("m_Shape").FindPropertyRelative("m_Sides").intValue=10;so.ApplyModifiedPropertiesWithoutUndo();extrude.Rebuild();
            var snapshot=Object.Instantiate(handle.GetComponent<MeshFilter>().sharedMesh);snapshot.name="Final_Cup_SplineHandle";var saved=MeshAsset(snapshot);
            // 실습과 동일한 SplineExtrude로 생성하고 결과를 저장한다. 고정 소품은 재생 중 다시 만들지 않는다.
            extrude.enabled=false;handle.GetComponent<MeshFilter>().sharedMesh=saved;handle.GetComponent<MeshRenderer>().sharedMaterial=accent;
        }
        static void CreatePicture(Transform parent)
        {
            var texture=FinalFriendPictureRasterizer.Create();string path=Textures+"/TwoFriends_TriangleRaster.png";File.WriteAllBytes(path,texture.EncodeToPNG());Object.DestroyImmediate(texture);AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);
            var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.textureCompression=TextureImporterCompression.Uncompressed;imp.filterMode=FilterMode.Bilinear;imp.wrapMode=TextureWrapMode.Clamp;imp.SaveAndReimport();
            var picture=Mat("Picture_Rasterized",Color.white,0,true);picture.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(path));EditorUtility.SetDirty(picture);
            var wood=Mat("Frame_LightWood",new Color(.69f,.47f,.28f),.18f);var frame=new GameObject("Picture_TwoFriendsAndFlower");frame.transform.SetParent(parent,false);
            float wallZ=FindWall();frame.transform.position=new Vector3(5.60f,1.92f,wallZ-.06f);
            Box(frame.transform,"Backing",Vector3.zero,new Vector3(.82f,.57f,.045f),wood);
            Box(frame.transform,"Frame_Top",new Vector3(0,.27f,-.03f),new Vector3(.86f,.045f,.055f),wood);Box(frame.transform,"Frame_Bottom",new Vector3(0,-.27f,-.03f),new Vector3(.86f,.045f,.055f),wood);
            Box(frame.transform,"Frame_Left",new Vector3(-.4075f,0,-.03f),new Vector3(.045f,.50f,.055f),wood);Box(frame.transform,"Frame_Right",new Vector3(.4075f,0,-.03f),new Vector3(.045f,.50f,.055f),wood);
            var m=new Mesh{name="Final_PicturePlane"};m.vertices=new[]{new Vector3(-.385f,-.25f,-.025f),new Vector3(-.385f,.25f,-.025f),new Vector3(.385f,.25f,-.025f),new Vector3(.385f,-.25f,-.025f)};m.uv=new[]{new Vector2(0,0),new Vector2(0,1),new Vector2(1,1),new Vector2(1,0)};m.triangles=new[]{0,1,2,0,2,3};m.RecalculateNormals();m.RecalculateBounds();MeshPart(frame.transform,"Rasterized_Triangle_Picture",MeshAsset(m),picture);
            PrefabUtility.SaveAsPrefabAssetAndConnect(frame,Prefabs+"/Final_FriendPicture.prefab",InteractionMode.AutomatedAction);
        }
        static float FindWall()
        {
            float closest=4.4f;
            foreach(var mf in Find("Pavilion").GetComponentsInChildren<MeshFilter>())
            {var go=new GameObject("Temporary wall sample");go.transform.SetPositionAndRotation(mf.transform.position,mf.transform.rotation);go.transform.localScale=mf.transform.lossyScale;var collider=go.AddComponent<MeshCollider>();collider.sharedMesh=mf.sharedMesh;Physics.SyncTransforms();for(int i=0;i<9;i++){var origin=new Vector3(5.4f+i*.05f,1.92f,.9f);if(collider.Raycast(new Ray(origin,Vector3.forward),out var hit,4))closest=Mathf.Min(closest,hit.point.z);}Object.DestroyImmediate(go);}
            return closest;
        }
        static void CreatePuddle(Transform parent)
        {
            const string settings=Root+"/Settings/";
            if(!File.Exists(settings+"Final_DecalRenderer.asset"))AssetDatabase.CopyAsset("Assets/S25/S25_Renderer.asset",settings+"Final_DecalRenderer.asset");
            if(!File.Exists(settings+"Final_DecalPipeline.asset"))AssetDatabase.CopyAsset("Assets/Settings/PC_RPAsset.asset",settings+"Final_DecalPipeline.asset");
            var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(settings+"Final_DecalPipeline.asset");var renderer=AssetDatabase.LoadAssetAtPath<UniversalRendererData>(settings+"Final_DecalRenderer.asset");
            var pipelineData=new SerializedObject(pipeline);pipelineData.FindProperty("m_RendererDataList").GetArrayElementAtIndex(0).objectReferenceValue=renderer;pipelineData.ApplyModifiedPropertiesWithoutUndo();EditorUtility.SetDirty(pipeline);
            var scope=parent.gameObject.AddComponent<FinalScenePipeline>();scope.originalPipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");scope.pipeline=pipeline;QualitySettings.renderPipeline=pipeline;
            const string graphPath=Root+"/Shaders/Final_Puddle.shadergraph";if(!File.Exists(graphPath)){AssetDatabase.CopyAsset("Assets/S25/S25_Puddle.shadergraph",graphPath);var graph=File.ReadAllText(graphPath).Replace("sin(UV.x*43.0 + sin(UV.y*29.0))*cos(UV.y*37.0)*0.5","sin(UV.x*12.0 + sin(UV.y*9.0))*cos(UV.y*11.0)*0.5").Replace("+n*0.15","+n*0.10");File.WriteAllText(graphPath,graph);AssetDatabase.ImportAsset(graphPath,ImportAssetOptions.ForceSynchronousImport);}
            var material=AssetDatabase.LoadAssetAtPath<Material>(Mats+"/Puddle_Decal.mat");if(!material){material=new Material(AssetDatabase.LoadAssetAtPath<Shader>(graphPath));AssetDatabase.CreateAsset(material,Mats+"/Puddle_Decal.mat");}material.SetColor("_Tint",new Color(.46f,.64f,.70f));EditorUtility.SetDirty(material);
            var puddle=new GameObject("Small_Puddle_Decal");puddle.transform.SetParent(parent,false);puddle.transform.SetPositionAndRotation(new Vector3(1.65f,FinalRampSurface.Height(1.65f,-2.65f)+.05f,-2.65f),Quaternion.Euler(90,0,18));var decal=puddle.AddComponent<DecalProjector>();decal.material=material;decal.size=new Vector3(1.90f,1.35f,.20f);decal.pivot=Vector3.zero;decal.drawDistance=50;
            PrefabUtility.SaveAsPrefabAssetAndConnect(puddle,Prefabs+"/Final_SmallPuddle.prefab",InteractionMode.AutomatedAction);
            var probe=new GameObject("Puddle_BakedEnvironmentProbe").AddComponent<ReflectionProbe>();probe.transform.SetParent(parent,false);probe.transform.position=new Vector3(1.65f,.50f,-2.65f);probe.mode=ReflectionProbeMode.Baked;probe.resolution=512;probe.hdr=true;probe.boxProjection=true;probe.size=new Vector3(15,8,15);probe.center=new Vector3(1,3,1);probe.blendDistance=1;probe.nearClipPlane=.05f;probe.farClipPlane=80;probe.intensity=1;probe.clearFlags=ReflectionProbeClearFlags.Skybox;
            var renderers=Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);var flags=renderers.Select(r=>GameObjectUtility.GetStaticEditorFlags(r.gameObject)).ToArray();var enabled=renderers.Select(r=>r.enabled).ToArray();decal.enabled=false;
            try{for(int i=0;i<renderers.Length;i++){bool moving=renderers[i].GetComponentsInParent<Transform>().Any(t=>t.name=="Chiikawa"||t.name=="Hachiware"||t.name=="Final_Rock");if(moving)renderers[i].enabled=false;else GameObjectUtility.SetStaticEditorFlags(renderers[i].gameObject,flags[i]|StaticEditorFlags.ReflectionProbeStatic);}AssetDatabase.SaveAssets();string output=Textures+"/Final_PavilionReflection.exr";if(!Lightmapping.BakeReflectionProbe(probe,output))throw new Exception("Final Reflection Probe Bake 실패");AssetDatabase.ImportAsset(output,ImportAssetOptions.ForceSynchronousImport);probe.customBakedTexture=AssetDatabase.LoadAssetAtPath<Cubemap>(output);probe.mode=ReflectionProbeMode.Custom;}
            finally{for(int i=0;i<renderers.Length;i++){renderers[i].enabled=enabled[i];GameObjectUtility.SetStaticEditorFlags(renderers[i].gameObject,flags[i]);}decal.enabled=true;}
        }
    }
}
