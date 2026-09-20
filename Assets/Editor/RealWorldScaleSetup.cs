using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Jump;
using Object = UnityEngine.Object;

public static class RealWorldScaleSetup
{
    const float Factor=0.15f;
    const string Marker="Real Scale Applied - 0.15";
    [MenuItem("Tools/Nature Project/Apply Real Scale And Solid Collisions")]
    public static void Apply()
    {
        var scene=EditorSceneManager.GetActiveScene();
        if(EditorApplication.isPlayingOrWillChangePlaymode || scene.path!="Assets/NightParkDigitalTwin.unity") return;
        if(GameObject.Find(Marker)) { Debug.Log("Real scale already applied; not scaling twice."); return; }
        var sequence=Object.FindAnyObjectByType<BridgeEntranceSequence>();
        var bridge=Object.FindObjectsByType<MeshFilter>().First(m=>m.name=="Bridge (1)");
        var pivot=bridge.transform.position;
        var axis=bridge.transform.forward;
        if(Vector3.Dot(sequence.arrival.position-sequence.player.transform.position,axis)<0) axis=-axis;
        EditorSceneManager.SaveScene(scene);
        var backup="Backups/BeforeRealScale-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity";
        Directory.CreateDirectory("Backups"); File.Copy(scene.path,backup);
        var roots=scene.GetRootGameObjects();
        var terrains=Object.FindObjectsByType<Terrain>();
        foreach(var root in roots)
        {
            bool keepSize=root.GetComponentInChildren<XROrigin>(true) || root==sequence.gameObject ||
                root.GetComponent<UnityEngine.EventSystems.EventSystem>() || root.name=="XR Interaction Manager";
            Undo.RecordObject(root.transform,"Normalize world dimensions");
            root.transform.position=(root.transform.position-pivot)*Factor;
            if(!keepSize) root.transform.localScale*=Factor;
        }
        // Terrain dimensions belong to TerrainData, not its Transform. Clone the source asset.
        int terrainIndex=0;
        foreach(var terrain in terrains)
        {
            var children=terrain.transform.Cast<Transform>().ToArray();
            foreach(var child in children) child.SetParent(null,true);
            var terrainData=Object.Instantiate(terrain.terrainData);
            terrainData.name="RealScaleTerrain"+terrainIndex;
            terrainData.size*=Factor;
            var path="Assets/Scene1/RealScaleTerrain"+(terrainIndex++)+".asset";
            AssetDatabase.CreateAsset(terrainData,AssetDatabase.GenerateUniqueAssetPath(path));
            Undo.RecordObject(terrain,"Assign real scale terrain");
            terrain.terrainData=terrainData;
            var collider=terrain.GetComponent<TerrainCollider>(); if(collider) collider.terrainData=terrainData;
            terrain.transform.localScale=Vector3.Scale(terrain.transform.localScale,new Vector3(1/Factor,1/Factor,1/Factor));
            foreach(var child in children) child.SetParent(terrain.transform,true);
        }
        var bounds=bridge.sharedMesh.bounds;
        float halfLength=bounds.extents.z*bridge.transform.lossyScale.z;
        var centre=bridge.transform.TransformPoint(bounds.center);
        var entry=Ground(centre-axis*(halfLength+3.8f));
        var landing=Ground(centre+axis*(halfLength+2.5f));
        sequence.transform.SetPositionAndRotation(entry,Quaternion.LookRotation(axis));
        sequence.player.transform.SetPositionAndRotation(entry+Vector3.up*0.06f,Quaternion.LookRotation(axis));
        sequence.player.transform.localScale=Vector3.one;
        sequence.player.CameraYOffset=1.7f;
        sequence.arrival.SetPositionAndRotation(landing+Vector3.up*0.06f,Quaternion.LookRotation(axis));
        sequence.approachPromptRadius=2.3f;
        foreach(var source in sequence.ambience)
        {
            if(source.name.Contains("Water")) { source.transform.position=centre-Vector3.up; source.minDistance=2; source.maxDistance=30; }
            if(source.name.Contains("birds")) { source.transform.position=entry+sequence.transform.right*8+Vector3.up*4; source.minDistance=3; source.maxDistance=35; }
        }
        var body=sequence.player.GetComponent<CharacterController>();
        body.height=1.8f; body.center=Vector3.up*0.9f; body.radius=0.28f; body.skinWidth=0.03f; body.stepOffset=0.25f;
        foreach(var transformer in sequence.player.GetComponentsInChildren<XRBodyTransformer>(true)) transformer.useCharacterControllerIfExists=true;
        foreach(var jump in sequence.player.GetComponentsInChildren<JumpProvider>(true)) { jump.jumpHeight=0.45f; jump.inAirJumpCount=0; }
        var preview=new SerializedObject(sequence.player.GetComponent<NatureDesktopPreview>());
        preview.FindProperty("walkSpeed").floatValue=1.4f; preview.FindProperty("jumpHeight").floatValue=0.45f; preview.ApplyModifiedProperties();
        int added=0, trees=0;
        foreach(var filter in Object.FindObjectsByType<MeshFilter>())
        {
            if(!filter.sharedMesh || filter.GetComponentInParent<XROrigin>() || filter.GetComponentInParent<BridgeEntranceSequence>()) continue;
            if(filter.GetComponentInParent<Rigidbody>()) continue;
            string asset=AssetDatabase.GetAssetPath(filter.sharedMesh).ToLowerInvariant();
            string name=filter.name.ToLowerInvariant();
            if(name.Contains("water") || name.Contains("cloud") || asset.Contains("/grass") || asset.Contains("/flower") || asset.Contains("/bush") || asset.Contains("/mushroom")) continue;
            if(filter.GetComponents<Collider>().Any(c=>c.enabled && !c.isTrigger)) continue;
            var renderer=filter.GetComponent<Renderer>(); if(!renderer || !renderer.enabled) continue;
            if(asset.Contains("/trees/") && !name.Contains("stump"))
            {
                // A trunk capsule blocks bodies without making the foliage an invisible wall.
                var b=filter.sharedMesh.bounds;
                var capsule=Undo.AddComponent<CapsuleCollider>(filter.gameObject);
                capsule.direction=1; capsule.height=b.size.y*0.62f;
                capsule.radius=Mathf.Max(0.08f/filter.transform.lossyScale.x,Mathf.Min(b.size.x,b.size.z)*0.11f);
                capsule.center=new Vector3(b.center.x,b.min.y+capsule.height*0.5f,b.center.z);
                trees++;
            }
            else
            {
                var meshCollider=Undo.AddComponent<MeshCollider>(filter.gameObject);
                meshCollider.sharedMesh=filter.sharedMesh; meshCollider.convex=false;
            }
            added++;
        }
        Physics.SyncTransforms();
        var marker=new GameObject(Marker); Undo.RegisterCreatedObjectUndo(marker,"Record real scale conversion");
        EditorSceneManager.MarkSceneDirty(scene); AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(scene);
        WorldScaleAudit.Audit();
        var report=new StringBuilder($"Backup: {backup}\nScale factor: {Factor}\nPlayer height: 1.80 m, desktop eye height: 1.70 m\nBridge width: {bounds.size.x*bridge.transform.lossyScale.x:F2} m\nBridge length: {bounds.size.z*bridge.transform.lossyScale.z:F2} m\nAdded solid colliders: {added}; tree trunks: {trees}\nSpawn: {sequence.player.transform.position}\n");
        Directory.CreateDirectory("Temp"); File.WriteAllText("Temp/RealScaleResult.txt",report.ToString());
        Debug.Log(report.ToString());
    }
    static Vector3 Ground(Vector3 p)
    {
        foreach(var t in Object.FindObjectsByType<Terrain>())
        { var local=p-t.transform.position; var s=t.terrainData.size; if(local.x>=0 && local.z>=0 && local.x<=s.x && local.z<=s.z) p.y=t.SampleHeight(p)+t.transform.position.y; }
        return p;
    }
}
