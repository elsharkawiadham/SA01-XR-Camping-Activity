using UnityEditor;
using UnityEngine;
using System.IO;
using System.Text;
public static class HandAssetAudit
{
 [MenuItem("Tools/Nature Project/Audit Human Hands")]
 static void Run() {
 var b=new StringBuilder();
 foreach(var side in new[]{"Left","Right"}) {
 var g=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Samples/XR Hands/1.8.1/HandVisualizer/Models/{side}Hand.fbx"));
 foreach(var t in g.GetComponentsInChildren<Transform>()) b.AppendLine($"{side} {t.name} pos={t.position:F3} rot={t.localEulerAngles:F1}");
 foreach(var r in g.GetComponentsInChildren<SkinnedMeshRenderer>()) b.AppendLine($"MESH {r.name} bounds={r.bounds} bones={r.bones.Length}");
 Object.DestroyImmediate(g); }
 File.WriteAllText("Temp/HumanHands.txt",b.ToString()); }
}
