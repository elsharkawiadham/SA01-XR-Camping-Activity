using System.Linq;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BridgeWalkabilityFix
{
    [MenuItem("Tools/Nature Project/Fix Bridge Walking Surface")]
    public static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var sequence = Object.FindAnyObjectByType<BridgeEntranceSequence>();
        if (!sequence) return;
        var bridge = Object.FindObjectsByType<MeshFilter>().FirstOrDefault(m => m.name == "Bridge (1)");
        if (!bridge) return;
        var deck = bridge.GetComponent<MeshCollider>();
        if (!deck) return;
        var existing = GameObject.Find("Bridge Walking Surface");
        if (existing) return;
        var bounds = bridge.sharedMesh.bounds;
        var transform = bridge.transform;
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        var heights = new List<float>();
        var positions = new List<Vector3>();
        float start = bounds.min.z + 0.3f, end = bounds.max.z - 0.3f;
        // Sample plank tops directly; build one continuous collision ribbon across the gaps.
        for (float z = start; z <= end + 0.001f; z += (end-start)/120f)
        {
            var p = transform.TransformPoint(new Vector3(bounds.center.x, 0, z));
            if (deck.Raycast(new Ray(p + Vector3.up*100, Vector3.down), out var hit, 200)) p.y=hit.point.y;
            else p.y = positions.Count > 0 ? positions[positions.Count-1].y : Ground(p).y;
            positions.Add(p);
        }
        var forward = transform.forward;
        var first = positions[0]; var last=positions[positions.Count-1];
        positions.Insert(0, Ground(first-forward*4));
        positions.Add(Ground(last+forward*4));
        float halfWidth = Mathf.Min(4f, bounds.extents.x * transform.lossyScale.x * 0.8f);
        for(int i=0;i<positions.Count;i++)
        {
            var p=positions[i] + Vector3.up*0.035f;
            if(i>0 && i<positions.Count-1)
                p.y=Mathf.Max(p.y, Mathf.Max(positions[i-1].y,positions[i+1].y)+0.035f);
            vertices.Add(p-transform.right*halfWidth);
            vertices.Add(p+transform.right*halfWidth);
            heights.Add(p.y);
            if(i>0) { int a=(i-1)*2; triangles.AddRange(new[]{a,a+2,a+1,a+1,a+2,a+3}); }
        }
        var mesh=new Mesh{name="Continuous bridge walk surface"};
        mesh.SetVertices(vertices); mesh.SetTriangles(triangles,0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
        string meshPath="Assets/Scene1/Meshes/BridgeWalkSurface.asset";
        var saved=AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
        if(saved) { EditorUtility.CopySerialized(mesh,saved); mesh=saved; }
        else AssetDatabase.CreateAsset(mesh,meshPath);
        var surface=new GameObject("Bridge Walking Surface",typeof(MeshCollider),typeof(BridgeFootstepSurface));
        Undo.RegisterCreatedObjectUndo(surface,"Fix bridge walking");
        surface.GetComponent<MeshCollider>().sharedMesh=mesh;
        // Keep generated world vertices stable if the environment is moved again.
        surface.transform.SetParent(bridge.transform,true);
        var approach = new GameObject("Bridge Jump Prompt Point").transform;
        approach.SetParent(bridge.transform,true);
        approach.position = Vector3.Distance(first,sequence.player.transform.position)<Vector3.Distance(last,sequence.player.transform.position) ? first : last;
        Undo.RecordObject(sequence,"Connect jump instructions");
        sequence.bridgeApproach=approach;
        sequence.desktopJumpPrompt=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Scene1/Audio/ParrotJumpDesktop.wav");
        sequence.questJumpPrompt=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Scene1/Audio/ParrotJumpQuest.wav");
        sequence.approachPromptRadius=4.5f;
        EditorUtility.SetDirty(sequence);
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(sequence.gameObject.scene);
        EditorSceneManager.SaveScene(sequence.gameObject.scene);
        Directory.CreateDirectory("Temp");
        File.WriteAllText("Temp/BridgeFixReport.txt",$"Surface samples: {positions.Count}\nHeight range: {heights.Min()} to {heights.Max()}\nApproach: {approach.position}\nDesktop voice: {sequence.desktopJumpPrompt != null}\nQuest voice: {sequence.questJumpPrompt != null}\n");
        Debug.Log("Bridge walking surface and proximity jump speech saved.");
        Validate();
    }
    [MenuItem("Tools/Nature Project/Validate Bridge Crossing")]
    public static void Validate()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) return;
        var surface=GameObject.Find("Bridge Walking Surface");
        if(!surface) return;
        var vertices=surface.GetComponent<MeshCollider>().sharedMesh.vertices;
        var points=new List<Vector3>();
        for(int i=0;i<vertices.Length;i+=2) points.Add(surface.transform.TransformPoint((vertices[i]+vertices[i+1])*0.5f));
        var test=new GameObject("Temporary bridge collision validation");
        try
        {
            test.layer=2;
            var body=test.AddComponent<CharacterController>();
            body.height=1.80f; body.center=Vector3.up*0.90f; body.radius=0.28f;
            body.stepOffset=0.25f; body.skinWidth=0.03f; body.slopeLimit=45;
            body.excludeLayers=1<<2;
            test.transform.position=points[0]+Vector3.up*0.12f;
            Physics.SyncTransforms();
            int blocked=-1;
            for(int i=1;i<points.Count;i++)
            {
                int ticks=0;
                for(;ticks<240;ticks++)
                {
                    var delta=points[i]-test.transform.position; delta.y=0;
                    if(delta.magnitude<0.08f) break;
                    body.Move(Vector3.ClampMagnitude(delta,2.2f/60f)+Vector3.down*0.06f);
                }
                if(ticks==240) { blocked=i; break; }
            }
            var difference=points[points.Count-1]-test.transform.position; difference.y=0;
            Directory.CreateDirectory("Temp");
            File.WriteAllText("Temp/BridgeCrossingValidation.txt",$"Character capsule crossing: {(blocked<0 ? "PASS" : "BLOCKED")}\nBlocked sample: {blocked}\nDistance from far end: {difference.magnitude:F3} m\nFinal position: {test.transform.position}\n");
        }
        finally { Object.DestroyImmediate(test); }
    }
    static Vector3 Ground(Vector3 p)
    {
        foreach(var terrain in Object.FindObjectsByType<Terrain>())
        {
            var local=p-terrain.transform.position; var size=terrain.terrainData.size;
            if(local.x>=0 && local.z>=0 && local.x<=size.x && local.z<=size.z)
                p.y=terrain.SampleHeight(p)+terrain.transform.position.y;
        }
        return p;
    }
}
