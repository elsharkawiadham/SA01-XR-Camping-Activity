using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Object=UnityEngine.Object;

public static class CampsiteOrganizationSetup
{
    [MenuItem("Tools/Nature Project/Organize Campsite And Log Prompt")]
    public static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) return;
        var e=Object.FindAnyObjectByType<BridgeEntranceSequence>(); var w=Object.FindAnyObjectByType<BridgeWeatherSequence>();
        if(!e || !w || e.gameObject.scene.path!="Assets/NightParkDigitalTwin.unity") return;
        var clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Scene1/Audio/ParrotJumpQuest.mp3");
        if(!clip) { Debug.LogError("Restored ParrotJumpQuest.mp3 could not be imported."); return; }
        Directory.CreateDirectory("Backups"); File.Copy(e.gameObject.scene.path,"Backups/BeforeOrganization-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity");
        Undo.RecordObject(e,"Reconnect restored jump clip"); e.questJumpPrompt=clip; e.bridgeApproach=null;
        e.parrotVoice.loop=false; w.flyingVoice.loop=false;
        e.parrotVoice.playOnAwake=false; w.flyingVoice.playOnAwake=false;
        var logs=Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)
            .Where(t=>t.gameObject.scene==e.gameObject.scene && IsLog(t.name)).ToArray();
        if(logs.Length==0) { Debug.LogError("No Log or Log1 objects found; scene organization cancelled."); return; }
        foreach(var log in logs)
        {
            if(log.GetComponentsInChildren<Collider>().Length==0)
                foreach(var mesh in log.GetComponentsInChildren<MeshFilter>())
                    if(mesh.sharedMesh) mesh.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh.sharedMesh;
        }
        var prompt=e.GetComponent<LogJumpPrompt>()??e.gameObject.AddComponent<LogJumpPrompt>();
        prompt.entrance=e; prompt.weather=w; prompt.logs=logs;
        var shader=Shader.Find("Nature/Guide Always Visible");
        if(!shader) throw new Exception("Overlay UI shader not imported.");
        const string materialPath="Assets/Scene1/Materials/Guide Always Visible.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(!material) { material=new Material(shader); AssetDatabase.CreateAsset(material,materialPath); }
        int uiCount=0;
        foreach(var graphic in Object.FindObjectsByType<Graphic>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(graphic.gameObject.scene!=e.gameObject.scene) continue;
            if(!graphic.GetComponent<CanvasRenderer>()) graphic.gameObject.AddComponent<CanvasRenderer>();
            graphic.material=material; uiCount++;
        }
        foreach(var canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            if(canvas.gameObject.scene!=e.gameObject.scene) continue;
            canvas.overrideSorting=true;
            canvas.sortingOrder=canvas.name.Contains("Fade")?32767:canvas.GetComponentInParent<ParrotGuidePresentation>()?1000:100;
        }
        var roots=e.gameObject.scene.GetRootGameObjects().Where(go=>!go.name.StartsWith("00 |")&&!go.name.StartsWith("01 |")&&!go.name.StartsWith("02 |")&&!go.name.StartsWith("03 |")&&!go.name.StartsWith("90 |")).ToArray();
        var systems=Group("00 | Systems"); var player=Group("01 | Player and Quest UI");
        var sequence=Group("02 | Story and Weather"); var environment=Group("03 | Environment"); var legacy=Group("90 | Inactive and Reference");
        float maximumShift=0;
        foreach(var go in roots)
        {
            Transform destination;
            string name=go.name.ToLowerInvariant();
            if(go==e.player.gameObject) destination=player;
            else if(go==e.gameObject || go==w.gameObject) destination=sequence;
            else if(!go.activeSelf || name.Contains("reference") || name.Contains("real scale applied")) destination=legacy;
            else if(go.GetComponent<Light>() || name.Contains("eventsystem") || name.Contains("volume") || name=="xr") destination=systems;
            else
            {
                string folder=name.Contains("tree")||name.Contains("stump")?"01 | Trees":name.Contains("rock")?"02 | Rocks":name.Contains("water")||go.GetComponent<Terrain>()?"00 | Ground and Water":name.Contains("bridge")?"03 | Bridge":name.Contains("log")||name.Contains("camp")||name.Contains("tent")||name.Contains("lantern")?"04 | Campsite Props":"05 | Plants and Scenery";
                destination=Group(folder,environment);
            }
            var position=go.transform.position; Undo.SetTransformParent(go.transform,destination,"Organize campsite");
            maximumShift=Mathf.Max(maximumShift,Vector3.Distance(position,go.transform.position));
        }
        EditorUtility.SetDirty(e); EditorUtility.SetDirty(prompt);
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(e.gameObject.scene); EditorSceneManager.SaveScene(e.gameObject.scene);
        File.WriteAllText("Temp/CampsiteOrganization.txt",$"Jump clip: {AssetDatabase.GetAssetPath(clip)}\nTargets: {string.Join(", ",logs.Select(t=>t.name))}\nOverlay graphics: {uiCount}\nRoot objects grouped: {roots.Length}\nMaximum position change: {maximumShift}\nWelcome/rain/jump: one per scene visit.\n");
    }
    static bool IsLog(string name)
    { var key=name.ToLowerInvariant().Replace(" ","").Replace("_","").Replace("(","").Replace(")",""); return key=="log"||key=="log1"; }
    static Transform Group(string name,Transform parent=null)
    {
        var found=parent?parent.Find(name):GameObject.Find(name)?.transform;
        if(found) return found;
        var t=new GameObject(name).transform; t.SetParent(parent,false); Undo.RegisterCreatedObjectUndo(t.gameObject,"Create hierarchy group"); return t;
    }
}
