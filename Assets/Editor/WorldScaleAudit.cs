using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class WorldScaleAudit
{
    [InitializeOnLoadMethod]
    static void Schedule() { EditorApplication.delayCall += Audit; }
    [MenuItem("Tools/Nature Project/Audit Dimensions And Collisions")]
    public static void Audit()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var scene=EditorSceneManager.GetActiveScene();
        if(scene.path!="Assets/NightParkDigitalTwin.unity") return;
        var report=new StringBuilder();
        foreach(var root in scene.GetRootGameObjects()) report.AppendLine($"ROOT {root.name} position={root.transform.position} scale={root.transform.lossyScale}");
        var meshes=Object.FindObjectsByType<MeshFilter>();
        foreach(var mesh in meshes)
        {
            var n=mesh.name.ToLower();
            if(!new[]{"bridge","tent","table","bench","lantern","tree","rock","sandwich","basket","backpack"}.Any(n.Contains)) continue;
            var renderer=mesh.GetComponent<Renderer>(); if(!renderer) continue;
            var b=mesh.sharedMesh.bounds;
            var size=Vector3.Scale(b.size,mesh.transform.lossyScale);
            report.AppendLine($"MESH {mesh.name} size={size.ToString("F3")} position={mesh.transform.position} collider={mesh.GetComponent<Collider>() != null} asset={AssetDatabase.GetAssetPath(mesh.sharedMesh)}");
        }
        foreach(var terrain in Object.FindObjectsByType<Terrain>()) report.AppendLine($"TERRAIN size={terrain.terrainData.size} scale={terrain.transform.lossyScale}");
        Directory.CreateDirectory("Temp"); File.WriteAllText("Temp/WorldScaleAudit.txt",report.ToString());
    }
}
