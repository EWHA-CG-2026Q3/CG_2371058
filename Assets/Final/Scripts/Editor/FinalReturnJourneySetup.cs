using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using FinalProject.Animation;
using System.Linq;
namespace FinalProject.EditorTools {
public static class FinalReturnJourneySetup {
 [MenuItem("Final/Animation/4. Set Up Return Journey")]
 public static void Apply(){var s=SceneManager.GetActiveScene();if(EditorApplication.isPlaying||s.path!="Assets/Final/Final_Landscape.unity")return;
 var all=s.GetRootGameObjects().SelectMany(x=>x.GetComponentsInChildren<Transform>(true)).ToArray();
 var push=all.Select(x=>x.GetComponent<FinalPushCycle>()).First(x=>x);
 var journey=push.GetComponent<FinalReturnJourney>();if(!journey)journey=Undo.AddComponent<FinalReturnJourney>(push.gameObject);
 Undo.RecordObjects(new Object[]{push,journey},"Connect Final return journey");journey.pushCycle=push;journey.emptySeat=all.First(x=>x.name=="Seat_Chiikawa_Empty");push.drivenByJourney=true;
 EditorUtility.SetDirty(push);EditorUtility.SetDirty(journey);EditorSceneManager.MarkSceneDirty(s);EditorSceneManager.SaveScene(s);
 }
}
}
