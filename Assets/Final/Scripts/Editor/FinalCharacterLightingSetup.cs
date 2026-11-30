using System;using System.IO;using System.Linq;using UnityEngine;using UnityEditor;using UnityEditor.SceneManagement;using UnityEngine.SceneManagement;
namespace FinalProject.EditorTools {
 public static class FinalCharacterLightingSetup {
  [MenuItem("Final/Lighting/Apply Soft Character Lighting")]
  public static void Apply(){
   if(EditorApplication.isPlaying||SceneManager.GetActiveScene().path!="Assets/Final/Final_Landscape.unity")throw new InvalidOperationException("Final_Landscape 편집 모드에서 실행하세요.");
   const string folder="Assets/Final/Materials/CharacterLighting";if(!AssetDatabase.IsValidFolder(folder))AssetDatabase.CreateFolder("Assets/Final/Materials","CharacterLighting");
   var shader=Shader.Find("Final/Character Soft Blinn Phong");if(!shader||ShaderUtil.ShaderHasError(shader))throw new Exception("Character shader compile error");
   foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<Transform>(true)).Where(t=>t.name=="Chiikawa"||t.name=="Hachiware"))
   foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true)){
    var mats=renderer.sharedMaterials;bool changed=false;
    for(int i=0;i<mats.Length;i++){
     var source=mats[i];if(!source)continue;
     // 눈, 입, 볼터치, 하이라이트 재질은 그대로 둔다. 흰 피부와 파란 털/무늬만 교체.
     if(!(source.name.EndsWith("_White")||source.name.EndsWith("_Blue")||source.name.EndsWith("_HeadPattern")))continue;
     string path=folder+"/"+source.name+"_SoftLight.mat";var copy=AssetDatabase.LoadAssetAtPath<Material>(path);
     if(!copy){copy=new Material(source);copy.name=source.name+"_SoftLight";AssetDatabase.CreateAsset(copy,path);}
     copy.shader=shader;copy.SetFloat("_SpecularStrength",.10f);copy.SetFloat("_Shininess",32);copy.SetFloat("_DiffuseStrength",.86f);EditorUtility.SetDirty(copy);mats[i]=copy;changed=true;
    }
    if(changed){Undo.RecordObject(renderer,"Soft character lighting");renderer.sharedMaterials=mats;PrefabUtility.RecordPrefabInstancePropertyModifications(renderer);EditorUtility.SetDirty(renderer);}
   }
   AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
  }
 }
}
