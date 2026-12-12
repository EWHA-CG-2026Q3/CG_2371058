using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.ProBuilder;
using UnityEngine.ProBuilder.MeshOperations;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace FinalProject.EditorTools
{
    // S26: ProBuilder 기본 도형을 편집한다. 원시 Mesh 배열로 주전자를 대신 만들지 않는다.
    public static class FinalTeapotBuilder
    {
        const string Root = "Assets/Final";
        const string Name = "TeaPot_ProBuilder";
        static string operations;

        [MenuItem("Final/New Props/Build S26 ProBuilder Teapot")]
        public static void Build()
        {
            var scene = SceneManager.GetActiveScene();
            if (EditorApplication.isPlaying || scene.path != Root + "/Final_Landscape.unity")
                throw new InvalidOperationException("Open Final_Landscape in Edit mode.");
            var parent = scene.GetRootGameObjects().First(x => x.name == "Final_NewProps").transform;
            var prior = parent.Find(Name);
            if (prior) Undo.DestroyObjectImmediate(prior.gameObject);
            var pot = new GameObject(Name);
            Undo.RegisterCreatedObjectUndo(pot, "Create S26 teapot");
            pot.transform.SetParent(parent, false);
            pot.transform.position = new Vector3(5.52f, 1.119f, .20f);
            var cream = Material("Teapot_Cream", new Color(.96f,.91f,.79f));
            var sage = Material("Teapot_Sage", new Color(.63f,.73f,.59f));
            operations = "S26 ProBuilder teapot\n";

            var body = Cylinder("Body", .10f, .22f, 0);
            InsertLoop(body, 0, .22f);
            InsertLoop(body, 0, .11f);
            InsertLoop(body, .11f, .22f);
            var v = body.positions.ToArray();
            float[] radii = {.075f, .111f, .125f, .111f, .077f};
            for (int i=0;i<v.Length;i++)
            {
                int ring = Mathf.Clamp(Mathf.RoundToInt(v[i].y/.055f),0,4);
                var radial = new Vector3(v[i].x,0,v[i].z);
                if (radial.sqrMagnitude > 1e-8f) radial = radial.normalized*radii[ring];
                v[i] = radial + Vector3.up*v[i].y;
            }
            body.positions = v;
            var neck = body.faces.Where(f=>f.distinctIndexes.All(i=>body.positions[i].y>.2199f)).ToArray();
            body.Extrude(neck,ExtrudeMethod.FaceNormal,.004f);
            operations += "Extrude: body neck +.004; lid Extrude is the second operation.\n";
            BevelRing(body, 0, .004f);
            Smooth(body, 1);
            Save(body, pot.transform, cream);

            var lid = Cylinder("Lid", .084f, .016f, 0);
            var cap = lid.faces.Where(f => f.distinctIndexes.All(i => lid.positions[i].y > .0159f)).ToArray();
            int before = lid.faceCount;
            lid.Extrude(cap, ExtrudeMethod.FaceNormal, .014f);
            if (lid.faceCount <= before) throw new Exception("Lid Extrude failed");
            operations += $"Extrude: lid faces {before} -> {lid.faceCount}, distance .014\n";
            v = lid.positions.ToArray();
            for (int i=0;i<v.Length;i++) if(v[i].y>.029f) {v[i].x*=.76f;v[i].z*=.76f;}
            lid.positions=v;
            BevelRing(lid, .03f, .003f);
            Smooth(lid, 2);
            Save(lid, pot.transform, sage);
            lid.transform.localPosition=Vector3.up*.219f;

            var knob=Cylinder("Lid_Knob",.022f,.030f,3);
            v=knob.positions.ToArray();
            for(int i=0;i<v.Length;i++)
            {
                float y=v[i].y;
                float scale=y<.008f?.72f:y<.016f?1f:.82f;
                v[i]=new Vector3(v[i].x*scale,y,v[i].z*scale);
            }
            knob.positions=v;
            int oldCount=knob.vertexCount;
            int[] top=Enumerable.Range(0,v.Length).Where(i=>v[i].y>.0299f).ToArray();
            // VertexEditing.MergeVertices is the package's Collapse Vertices implementation.
            if(knob.MergeVertices(top,false)<0)throw new Exception("Knob Collapse failed");
            operations+=$"Collapse: knob top {top.Length} indices, vertices {oldCount} -> {knob.vertexCount}\n";
            Smooth(knob,3);
            Save(knob,lid.transform,sage);
            knob.transform.localPosition=Vector3.up*.029f;

            var spout=ShapeGenerator.GeneratePipe(PivotLocation.Center,.037f,.17f,.009f,16,5);
            spout.name="Spout_OpenPipe";
            NormalizeBase(spout);
            foreach(var face in spout.faces)
            {
                float low=face.distinctIndexes.Min(i=>spout.positions[i].y),high=face.distinctIndexes.Max(i=>spout.positions[i].y);
                face.smoothingGroup=high-low>.001f?4:0;
            }
            v=spout.positions.ToArray();
            for(int i=0;i<v.Length;i++)
            {
                float t=v[i].y/.17f;
                var tangent=new Vector3(.16f,.13f+.06f*t,0).normalized;
                var cross=new Vector3(tangent.y,-tangent.x,0);
                var center=new Vector3(.075f+.16f*t,.085f+.13f*t+.03f*t*t,0);
                v[i]=center+(cross*v[i].x+Vector3.forward*v[i].z)*(1-.40f*t);
            }
            spout.positions=v;
            Save(spout,pot.transform,cream);

            var handle=ShapeGenerator.GenerateTorus(PivotLocation.Center,12,24,.095f,.016f,true,360,360);
            handle.name="Handle";
            foreach(var face in handle.faces)face.smoothingGroup=5;
            Save(handle,pot.transform,sage);
            handle.transform.localPosition=new Vector3(-.137f,.127f,0);
            handle.transform.localRotation=Quaternion.Euler(90,0,0);

            // Merge all edited parts into one editable ProBuilder object and mesh.
            var pieces=pot.GetComponentsInChildren<ProBuilderMesh>();
            CombineMeshes.Combine(pieces,body);
            var combined=Object.Instantiate(body.GetComponent<MeshFilter>().sharedMesh);
            string combinedPath=Root+"/Meshes/NewProps/Final_Teapot_Combined.asset";
            var stored=AssetDatabase.LoadAssetAtPath<Mesh>(combinedPath);
            if(stored){EditorUtility.CopySerialized(combined,stored);Object.DestroyImmediate(combined);}else{AssetDatabase.CreateAsset(combined,combinedPath);stored=combined;}
            body.GetComponent<MeshFilter>().sharedMesh=stored;
            var bodyData=new SerializedObject(body);bodyData.FindProperty("m_Mesh").objectReferenceValue=stored;bodyData.ApplyModifiedPropertiesWithoutUndo();body.preserveMeshAssetOnDestroy=true;
            foreach(var piece in pieces.Reverse())if(piece && piece!=body)Object.DestroyImmediate(piece.gameObject);
            body.name="Teapot_SingleProBuilderMesh";
            var label=pot.AddComponent<FinalLabel>();
            var so=new SerializedObject(label);
            so.FindProperty("label").stringValue="[기말] ProBuilder 메시: 네 도구로 만든 주전자";
            so.FindProperty("offset").vector3Value=new Vector3(0,.45f,-.4f);
            so.ApplyModifiedPropertiesWithoutUndo();
            var oldLabel=parent.Find("Picture_TwoFriendsAndFlower")?.GetComponent<FinalLabel>();
            if(oldLabel)Object.DestroyImmediate(oldLabel);
            PrefabUtility.SaveAsPrefabAssetAndConnect(pot,Root+"/Prefabs/NewProps/Final_ProBuilderTeapot.prefab",InteractionMode.AutomatedAction);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log(operations+"Saved ProBuilder body / lid and knob / open spout / handle.\n"+Inspect(pot));
        }

        static Material Material(string name,Color color)
        {
            string path=Root+"/Materials/NewProps/"+name+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,path);}
            m.SetColor("_BaseColor",color);m.SetFloat("_Smoothness",.28f);EditorUtility.SetDirty(m);return m;
        }
        static ProBuilderMesh Cylinder(string name,float radius,float height,int cuts)
        {var p=ShapeGenerator.GenerateCylinder(PivotLocation.Center,24,radius,height,cuts);p.name=name;NormalizeBase(p);return p;}
        static void NormalizeBase(ProBuilderMesh p)
        {var v=p.positions.ToArray();float min=v.Min(x=>x.y);for(int i=0;i<v.Length;i++)v[i].y-=min;p.positions=v;}
        static void InsertLoop(ProBuilderMesh p,float low,float high)
        {
            // Same Connect(edge-ring) operation used by S26's InsertEdgeLoop menu action.
            // On a cylinder, the edge ring is every vertical edge spanning this height band.
            var edges=p.faces.SelectMany(f=>f.edges).Where(e=>
                Mathf.Abs(Mathf.Min(p.positions[e.a].y,p.positions[e.b].y)-low)<.0001f &&
                Mathf.Abs(Mathf.Max(p.positions[e.a].y,p.positions[e.b].y)-high)<.0001f).ToArray();
            int before=p.faceCount;
            var result=p.Connect(edges);
            if(result.item2==null||result.item2.Length==0)throw new Exception("Insert Edge Loop failed");
            operations+=$"Insert Edge Loop: y {(low+high)/2:F4}, faces {before} -> {p.faceCount}\n";
        }
        static void BevelRing(ProBuilderMesh p,float y,float amount)
        {
            var edges=p.faces.SelectMany(f=>f.edges).Where(e=>
                Mathf.Abs(p.positions[e.a].y-y)<.0001f && Mathf.Abs(p.positions[e.b].y-y)<.0001f &&
                new Vector2(p.positions[e.a].x,p.positions[e.a].z).magnitude>.01f &&
                new Vector2(p.positions[e.b].x,p.positions[e.b].z).magnitude>.01f).ToList();
            int before=p.faceCount;
            var faces=Bevel.BevelEdges(p,edges,amount);
            if(faces==null||faces.Count==0)throw new Exception("Bevel failed");
            foreach(var face in faces)face.smoothingGroup=0;
            operations+=$"Bevel: {p.name}, faces {before} -> {p.faceCount}, amount {amount}\n";
        }
        static void Smooth(ProBuilderMesh p,int group)
        {
            foreach(var f in p.faces)
            {
                float low=f.distinctIndexes.Min(i=>p.positions[i].y),high=f.distinctIndexes.Max(i=>p.positions[i].y);
                f.smoothingGroup=high-low>.007f?group:0;
            }
        }
        static void Save(ProBuilderMesh p,Transform parent,Material material)
        {
            p.transform.SetParent(parent,false);p.transform.localPosition=Vector3.zero;
            p.ToMesh();p.Refresh();
            var mesh=Object.Instantiate(p.GetComponent<MeshFilter>().sharedMesh);
            mesh.name="Final_Teapot_"+p.name;
            var saved=FinalRequirementsSetup.SaveMesh(mesh,Root+"/Meshes/NewProps/"+mesh.name+".asset");
            p.GetComponent<MeshFilter>().sharedMesh=saved;
            var so=new SerializedObject(p);so.FindProperty("m_Mesh").objectReferenceValue=saved;so.ApplyModifiedPropertiesWithoutUndo();
            p.preserveMeshAssetOnDestroy=true;
            p.GetComponent<MeshRenderer>().sharedMaterial=material;
            var c=p.GetComponent<Collider>();if(c)Object.DestroyImmediate(c);
        }
        public static string Inspect(GameObject root)
        {return string.Join("\n",root.GetComponentsInChildren<ProBuilderMesh>().Select(p=>$"{p.name}: vertices={p.vertexCount}, faces={p.faceCount}, groups={string.Join(",",p.faces.Select(f=>f.smoothingGroup).Distinct())}"));}
    }
}
