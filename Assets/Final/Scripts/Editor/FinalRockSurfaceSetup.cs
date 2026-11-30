using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using FinalProject.Animation;
using FinalProject.Environment;
namespace FinalProject.EditorTools
{
    public static class FinalRockSurfaceSetup
    {
        [MenuItem("Final/Environment/8. Apply Subtle Rock Vertex Colors")]
        public static void Apply()
        {
            var scene=SceneManager.GetActiveScene();
            if(EditorApplication.isPlaying||scene.path!="Assets/Final/Final_Landscape.unity")return;
            var cycle=Object.FindFirstObjectByType<FinalPushCycle>();
            if(!cycle)throw new System.InvalidOperationException("Final 돌 참조가 없습니다.");
            // 두 크기의 Final 돌에 색 채널만 추가한다. 정점/삼각형/법선/원본 데이터는 그대로 둔다.
            foreach(string name in new[]{"Final_Rock_RingMesh","Final_Rock_75Percent"})
            {
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Final/Meshes/Environment/"+name+".asset");
                Undo.RecordObject(mesh,"돌 정점 색상");FinalRockGeometry.ApplyVertexColors(mesh);EditorUtility.SetDirty(mesh);
            }
            const string path="Assets/Final/Materials/Environment/Mat_Final_Rock_VertexColor.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            var shader=Shader.Find("Final/Rock Vertex Lit");if(!shader)throw new System.InvalidOperationException("돌 정점 색상 셰이더가 없습니다.");
            if(!material){material=new Material(shader);AssetDatabase.CreateAsset(material,path);}
            material.shader=shader;material.SetColor("_BaseColor",Color.white);material.SetFloat("_Smoothness",.1f);EditorUtility.SetDirty(material);
            var renderer=cycle.rock.GetComponent<MeshRenderer>();Undo.RecordObject(renderer,"돌 전용 재질");renderer.sharedMaterial=material;PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);
            const string prefabPath="Assets/Final/Prefabs/Environment/Final_Rock.prefab";
            var prefab=PrefabUtility.LoadPrefabContents(prefabPath);
            try{prefab.GetComponent<MeshRenderer>().sharedMaterial=material;PrefabUtility.SaveAsPrefabAsset(prefab,prefabPath);}
            finally{PrefabUtility.UnloadPrefabContents(prefab);}
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
    }
}
