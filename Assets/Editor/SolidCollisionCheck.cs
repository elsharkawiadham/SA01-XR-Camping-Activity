using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
public static class SolidCollisionCheck
{
    [InitializeOnLoadMethod]
    static void Schedule()
    {
        EditorApplication.delayCall += () =>
        {
            if(!EditorApplication.isPlayingOrWillChangePlaymode && GameObject.Find("Real Scale Applied - 0.15")) Run();
        };
    }
    [MenuItem("Tools/Nature Project/Check Human Collision")]
    public static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) return;
        Physics.SyncTransforms();
        var output=new StringBuilder();
        var sequence=Object.FindAnyObjectByType<BridgeEntranceSequence>();
        var player=sequence.player;
        output.AppendLine($"Player scale={player.transform.lossyScale}, height={player.GetComponent<CharacterController>().height}");
        foreach(var destination in new[]{player.transform,sequence.arrival})
        {
            var p=destination.position;
            var obstacles=Physics.OverlapCapsule(p+Vector3.up*0.38f,p+Vector3.up*1.52f,0.27f,~(1<<2),QueryTriggerInteraction.Ignore)
                .Where(c=>!c.transform.IsChildOf(player.transform)).ToArray();
            output.AppendLine($"Clearance {destination.name}: {(obstacles.Length==0 ? "PASS" : string.Join(", ",obstacles.Select(c=>c.name)))}");
        }
        var tree=Object.FindObjectsByType<CapsuleCollider>().FirstOrDefault(c=>c.name.ToLower().Contains("tree") && c.bounds.size.y>2);
        var rock=Object.FindObjectsByType<MeshCollider>().FirstOrDefault(c=>c.name.ToLower().Contains("rock") && c.bounds.size.y>2);
        foreach(var obstacle in new Collider[]{tree,rock})
        {
            if(!obstacle) continue;
            var go=new GameObject("Temporary solid-object test");
            try
            {
                go.layer=2;
                var body=go.AddComponent<CharacterController>();
                body.height=1.8f; body.center=Vector3.up*0.9f; body.radius=0.28f; body.skinWidth=0.03f; body.excludeLayers=1<<2;
                var b=obstacle.bounds;
                go.transform.position=b.center-Vector3.up*0.9f-Vector3.right*(b.extents.x+1);
                Physics.SyncTransforms();
                float start=go.transform.position.x;
                float requested=b.size.x+2;
                for(float d=0;d<requested;d+=0.04f) body.Move(Vector3.right*0.04f);
                float moved=go.transform.position.x-start;
                output.AppendLine($"Obstacle {obstacle.name}: {(moved<requested-0.2f ? "BLOCKED AS EXPECTED" : "FAILED")} requested={requested:F2}m moved={moved:F2}m");
            }
            finally { Object.DestroyImmediate(go); }
        }
        Directory.CreateDirectory("Temp"); File.WriteAllText("Temp/HumanCollisionCheck.txt",output.ToString());
        BridgeWalkabilityFix.Validate();
    }
}
