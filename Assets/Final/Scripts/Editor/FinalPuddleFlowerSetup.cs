using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.SceneManagement;using UnityEngine.Rendering;using UnityEngine.Rendering.Universal;using FinalProject.Environment;
namespace FinalProject.EditorTools {
 public static class FinalPuddleFlowerSetup {
 static Transform Find(string n)=>SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).First(t=>t.name==n);
 [MenuItem("Final/New Props/2. Place Puddle by Flower and Bake")]
 public static void Apply(){if(EditorApplication.isPlaying||SceneManager.GetActiveScene().path!="Assets/Final/Final_Landscape.unity")throw new Exception("Final edit mode required");
 var flower=Find("Flower_1");var reflectionPoint=new Vector3(3.25f,0,-2.45f);
 var puddle=UnityEngine.Object.FindObjectsByType<DecalProjector>(FindObjectsSortMode.None).First(d=>d.material&&d.material.name=="Puddle_Decal");puddle.transform.position=new Vector3(reflectionPoint.x,FinalRampSurface.Height(reflectionPoint.x,reflectionPoint.z)+.15f,reflectionPoint.z);puddle.size=new Vector3(1.8f,1.8f,.65f);
 var flowerNew=new Vector3(3.0f,0,-1.55f);flowerNew.y=FinalRampSurface.Height(flowerNew.x,flowerNew.z)-.002f;flower.position=flowerNew;PrefabUtility.RecordPrefabInstancePropertyModifications(flower);puddle.material.SetColor("_Tint",new Color(.65f,.80f,.85f));EditorUtility.SetDirty(puddle.material);PrefabUtility.RecordPrefabInstancePropertyModifications(puddle);PrefabUtility.RecordPrefabInstancePropertyModifications(puddle.transform);
 var probe=Find("Puddle_BakedEnvironmentProbe").GetComponent<ReflectionProbe>();probe.transform.position=reflectionPoint+Vector3.up*.03f;probe.center=new Vector3(0,.30f,0);probe.size=new Vector3(2.3f,.70f,2.3f);probe.boxProjection=true;probe.importance=10;probe.intensity=4f;probe.resolution=1024;probe.mode=ReflectionProbeMode.Baked;
 var renderers=UnityEngine.Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None);var enabled=renderers.Select(r=>r.enabled).ToArray();var flags=renderers.Select(r=>GameObjectUtility.GetStaticEditorFlags(r.gameObject)).ToArray();puddle.enabled=false;
 try{for(int i=0;i<renderers.Length;i++){if(renderers[i].GetComponentsInParent<Transform>().Any(x=>x.name=="Chiikawa"||x.name=="Final_Rock"))renderers[i].enabled=false;else GameObjectUtility.SetStaticEditorFlags(renderers[i].gameObject,flags[i]|StaticEditorFlags.ReflectionProbeStatic);}string path="Assets/Final/Textures/NewProps/Final_PavilionReflection.exr";if(!Lightmapping.BakeReflectionProbe(probe,path))throw new Exception("Bake failed");AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);probe.customBakedTexture=AssetDatabase.LoadAssetAtPath<Cubemap>(path);probe.mode=ReflectionProbeMode.Custom;}
 finally{for(int i=0;i<renderers.Length;i++){renderers[i].enabled=enabled[i];GameObjectUtility.SetStaticEditorFlags(renderers[i].gameObject,flags[i]);}puddle.enabled=true;}
 EditorUtility.SetDirty(probe);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
 }
 }
}
