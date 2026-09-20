using System.Linq;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

public static class NatureXRSetup
{
    [InitializeOnLoadMethod]
    static void RefreshAudit()
    {
        EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode && EditorSceneManager.GetActiveScene().path == "Assets/NightParkDigitalTwin.unity") Audit();
        };
    }
    [MenuItem("Tools/Nature Project/Configure XR Foundation")]
    public static void Configure()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != "Assets/NightParkDigitalTwin.unity" || EditorApplication.isPlaying)
            throw new System.InvalidOperationException("Open the saved NightParkDigitalTwin scene outside Play mode first.");
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
            "Assets/Samples/XR Interaction Toolkit/3.5.1/Starter Assets/Prefabs/XR Origin (XR Rig).prefab");
        if (!prefab) throw new System.InvalidOperationException("The Starter Assets rig is missing.");
        var all = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Transform>(true)).ToArray();
        var rig = all.FirstOrDefault(t => t.name == "Nature XR Player")?.GetComponent<XROrigin>();
        if (!rig)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            Undo.RegisterCreatedObjectUndo(instance, "Create nature XR player");
            instance.name = "Nature XR Player";
            rig = instance.GetComponent<XROrigin>();
            var start = new Vector3(-3317.06f, 78.71f, 27.5f);
            foreach (var terrain in Object.FindObjectsByType<Terrain>())
            {
                var local = start - terrain.transform.position;
                var size = terrain.terrainData.size;
                if (local.x >= 0 && local.z >= 0 && local.x <= size.x && local.z <= size.z)
                    start.y = terrain.SampleHeight(start) + terrain.transform.position.y + 0.12f;
            }
            instance.transform.SetPositionAndRotation(start, Quaternion.Euler(0, 207.15f, 0));
            rig.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            instance.AddComponent<NatureDesktopPreview>();
        }
        foreach (var old in all.Where(t => t.parent == null && (t.name == "XR Origin (VR)" || t.name == "Camera")))
        {
            Undo.RecordObject(old.gameObject, "Disable previous camera rig");
            old.gameObject.SetActive(false);
        }
        if (!Object.FindAnyObjectByType<XRInteractionManager>())
        {
            var manager = new GameObject("XR Interaction Manager", typeof(XRInteractionManager));
            Undo.RegisterCreatedObjectUndo(manager, "Create interaction manager");
        }
        var provider = rig.GetComponentInChildren<TeleportationProvider>(true);
        int mask = 0;
        foreach (var ray in rig.GetComponentsInChildren<XRRayInteractor>(true))
            if (ray.name.Contains("Teleport")) mask |= ray.interactionLayers.value;
        foreach (var terrain in Object.FindObjectsByType<Terrain>())
        {
            var area = terrain.GetComponent<TeleportationArea>() ?? Undo.AddComponent<TeleportationArea>(terrain.gameObject);
            Undo.RecordObject(area, "Configure terrain teleportation");
            area.teleportationProvider = provider;
            area.interactionLayers = mask == 0 ? ~0 : mask;
            area.colliders.Clear();
            area.colliders.Add(terrain.GetComponent<TerrainCollider>());
            EditorUtility.SetDirty(area);
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = rig.gameObject;
        Audit();
        Debug.Log("Nature XR foundation configured and saved. Desktop: WASD and hold right mouse. Headset verification still required.");
    }

    [MenuItem("Tools/Nature Project/Audit Scene")]
    public static void Audit()
    {
        var scene = EditorSceneManager.GetActiveScene();
        var output = new StringBuilder();
        output.AppendLine("Scene: " + scene.path);
        foreach (var root in scene.GetRootGameObjects())
            output.AppendLine($"Root: {root.name} active={root.activeSelf} position={root.transform.position}");
        foreach (var camera in Object.FindObjectsByType<Camera>())
            output.AppendLine($"Camera: {camera.name} enabled={camera.enabled} position={camera.transform.position}");
        foreach (var terrain in Object.FindObjectsByType<Terrain>())
            output.AppendLine($"Terrain: {terrain.name} position={terrain.transform.position} size={terrain.terrainData.size}");
        foreach (var t in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)))
            if (t.name.ToLower().Contains("bridge"))
            {
                output.AppendLine($"BRIDGE: {t.name} pos={t.position} rotation={t.eulerAngles} scale={t.lossyScale}");
                foreach (var r in t.GetComponentsInChildren<Renderer>()) output.AppendLine($"  MESH: {r.name} bounds={r.bounds} local={r.localBounds}");
            }
        foreach (var root in scene.GetRootGameObjects())
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0)
                    output.AppendLine("MISSING SCRIPT: " + t.name);
        foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>())
            if (behaviour && behaviour.GetType().Namespace?.Contains("XR.Interaction") == true)
                output.AppendLine($"XR: {behaviour.GetType().Name} on {behaviour.name} enabled={behaviour.enabled}");
        File.WriteAllText("Temp/NatureSceneAudit.txt", output.ToString());
    }
}
