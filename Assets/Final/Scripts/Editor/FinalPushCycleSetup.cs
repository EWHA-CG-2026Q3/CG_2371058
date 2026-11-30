using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using FinalProject.Animation;
using FinalProject.Environment;
namespace FinalProject.EditorTools
{
 public static class FinalPushCycleSetup
 {
 [MenuItem("Final/Animation/1. Set Up Push Cycle")]
 public static void Setup(){var s=SceneManager.GetActiveScene();if(EditorApplication.isPlaying||s.isDirty||s.path!="Assets/Final/Final_Landscape.unity")throw new System.Exception("저장된 Final_Landscape 편집 상태에서 실행하세요.");
 var g=GameObject.Find("Final_PushCycle");if(!g)g=new GameObject("Final_PushCycle");var a=g.GetComponent<FinalPushCycle>();if(!a)a=g.AddComponent<FinalPushCycle>();
 a.rock=GameObject.Find("Final_Rock").GetComponent<MeshFilter>();a.chiikawa=GameObject.Find("Chiikawa").transform;a.restData=AssetDatabase.LoadAssetAtPath<FinalRockRestData>("Assets/Final/Meshes/Environment/Final_Rock_RestData.asset");a.period=12;a.effectiveRadius=.55f;
 EditorUtility.SetDirty(a);EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);AssetDatabase.SaveAssets();Debug.Log("5단계 밀기 반복 설정 저장 완료");}
 }
}
