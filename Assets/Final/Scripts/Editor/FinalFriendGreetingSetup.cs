using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using FinalProject.Animation;
namespace FinalProject.EditorTools
{
 public static class FinalFriendGreetingSetup
 {
  [MenuItem("Final/Animation/2. Set Up Friend Greeting")]
  public static void Setup()
  {
   var scene=SceneManager.GetActiveScene();
   if(EditorApplication.isPlaying||scene.path!="Assets/Final/Final_Landscape.unity")throw new System.InvalidOperationException("Final_Landscape의 편집 상태에서 실행하세요.");
   var cycle=Object.FindFirstObjectByType<FinalPushCycle>();
   if(!cycle)throw new System.InvalidOperationException("기존 돌 밀기 주기가 필요합니다.");
   var greeting=cycle.GetComponent<FinalFriendGreeting>();if(!greeting)greeting=Undo.AddComponent<FinalFriendGreeting>(cycle.gameObject);
   Undo.RecordObject(greeting,"하치와레 인사 연결");
   greeting.pushCycle=cycle;greeting.chiikawa=cycle.chiikawa;greeting.hachiware=GameObject.Find("Hachiware").transform;
   greeting.armLift=45f;greeting.waveAngle=16f;
   EditorUtility.SetDirty(greeting);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
  }
 }
}
