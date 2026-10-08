using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public static class CampsiteSurvivalSetup
{
    [MenuItem("Campsite/Configure Runtime Lighting")]
    public static void ConfigureRuntimeLighting()
    {
        EditorSceneManager.OpenScene(CampsiteProject.MainScene);
        var sequence=Object.FindAnyObjectByType<BridgeEntranceSequence>();
        var survival=Object.FindAnyObjectByType<CampsiteSurvival>();
        if(!sequence || !survival) throw new System.Exception("Campsite runtime lighting components are missing");
        var directional=Object.FindObjectsByType<Light>().Where(l=>l.type==LightType.Directional).ToArray();
        foreach(var light in directional) light.lightmapBakeType=LightmapBakeType.Realtime;
        if(!sequence.sunriseLight) sequence.sunriseLight=directional.FirstOrDefault(l=>l.enabled);
        foreach(var light in survival.lanterns) if(light) light.lightmapBakeType=LightmapBakeType.Realtime;
        EditorUtility.SetDirty(sequence);
        foreach(var light in directional) EditorUtility.SetDirty(light);
        foreach(var light in survival.lanterns) if(light) EditorUtility.SetDirty(light);
        EditorSceneManager.SaveScene(sequence.gameObject.scene);
        AssetDatabase.SaveAssets();
    }

    [MenuItem("Campsite/Configure Survival Interactions")]
    public static void Apply()
    {
        EditorSceneManager.OpenScene(CampsiteProject.MainScene);
        var q=Object.FindAnyObjectByType<CampfireWoodQuest>();
        if(q.GetComponent<CampsiteSurvival>()) throw new System.Exception("Survival is already configured; edit its Inspector settings instead.");
        var all=Object.FindObjectsByType<Transform>();
        var s=q.gameObject.AddComponent<CampsiteSurvival>(); s.quest=q; q.survival=s;
        q.placementRadius=1.25f; q.placementHeight=1.5f;
        var tent=all.First(t=>t.name=="Closed Green Tent");
        s.closedTent=tent.gameObject;
        var open=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Nature Pack - PBA - URP/Prefabs/Camp/Open Green Tent.prefab"),tent.parent);
        var openModelScale=open.transform.localScale;
        open.transform.localPosition=tent.localPosition; open.transform.localRotation=tent.localRotation; open.transform.localScale=Vector3.Scale(tent.localScale,openModelScale);
        s.openTent=open;
        Item(tent.gameObject,q,CampfireQuestItem.Kind.Tent);
        foreach(var mesh in open.GetComponentsInChildren<MeshFilter>())
            if(mesh.sharedMesh && !mesh.GetComponent<Collider>()) mesh.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh.sharedMesh;
        Item(open,q,CampfireQuestItem.Kind.Tent); open.SetActive(false);
        var axe=all.First(t=>t.name=="Axe");
        foreach(var c in axe.GetComponentsInChildren<MeshCollider>()) c.convex=true;
        s.axe=Item(axe.gameObject,q,CampfireQuestItem.Kind.Axe);
        s.axeHead=axe.GetComponentsInChildren<Transform>().First(t=>t.name=="Axe Head");
        if(!axe.GetComponent<Rigidbody>()) axe.gameObject.AddComponent<Rigidbody>().isKinematic=true;
        var stump=all.Where(t=>t.name.StartsWith("Tree_Stump") && t.GetComponent<Collider>()).OrderBy(t=>(t.position-axe.position).sqrMagnitude).First();
        s.choppingBlock=stump.GetComponent<Collider>(); Item(stump.gameObject,q,CampfireQuestItem.Kind.ChopTarget);
        s.woodSpawn=new GameObject("Chopped Wood Spawn").transform; s.woodSpawn.SetParent(q.transform,true);
        s.woodSpawn.position=s.choppingBlock.bounds.center+Vector3.up*(s.choppingBlock.bounds.extents.y+.3f)+Vector3.right*1.1f;
        var copy=Object.Instantiate(q.wood[0].gameObject);
        copy.name="Chopped Firewood"; copy.transform.SetParent(null); copy.transform.localScale=q.wood[0].lossyScale;
        var item=copy.GetComponent<CampfireQuestItem>(); item.kind=CampfireQuestItem.Kind.FuelWood; item.quest=null; item.index=-1;
        s.fuelPrefab=PrefabUtility.SaveAsPrefabAsset(copy,"Assets/Scene1/ChoppedFirewood.prefab"); Object.DestroyImmediate(copy);
        var lanternRoots=all.Where(t=>t.name=="Lantern (1)" && t.GetComponent<Renderer>()).ToArray();
        s.lanterns=lanternRoots.Select(t=>
        {
            Item(t.gameObject,q,CampfireQuestItem.Kind.Lantern);
            var lights=t.GetComponentsInChildren<Light>(true);
            var l=lights.FirstOrDefault();
            if(!l) { l=new GameObject("Switchable Lantern Light").AddComponent<Light>(); l.transform.SetParent(t,false); l.transform.position=t.GetComponent<Renderer>().bounds.center+Vector3.up*.12f; }
            l.type=LightType.Point; l.color=new Color(1,.68f,.3f); l.range=7; l.intensity=2; l.shadows=LightShadows.Soft; l.enabled=false; l.lightmapBakeType=LightmapBakeType.Realtime;
            foreach(var other in lights) if(other!=l) other.enabled=false;
            return l;
        }).ToArray();
        s.nightSpeech=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Scene1/Audio/ParrotNightWarning.mp3");
        if(!s.nightSpeech) throw new System.Exception("Night voice clip is missing");
        EditorUtility.SetDirty(q); EditorUtility.SetDirty(s);
        EditorSceneManager.SaveScene(q.gameObject.scene); AssetDatabase.SaveAssets();
        Debug.Log("SURVIVAL SETUP PASS: tent, axe, wood supply, lanterns, sunset and fuel configured");
    }
    static CampfireQuestItem Item(GameObject go,CampfireWoodQuest q,CampfireQuestItem.Kind kind)
    {
        if(!go.GetComponent<XRSimpleInteractable>()) go.AddComponent<XRSimpleInteractable>();
        var item=go.GetComponent<CampfireQuestItem>()??go.AddComponent<CampfireQuestItem>(); item.quest=q; item.kind=kind;
        return item;
    }
    public static void AddTentHandle()
    {
        EditorSceneManager.OpenScene(CampsiteProject.MainScene);
        var q=Object.FindAnyObjectByType<CampfireWoodQuest>(); var s=q.survival;
        if(GameObject.Find("Tent Door Handle")) return;
        var handle=GameObject.CreatePrimitive(PrimitiveType.Sphere); handle.name="Tent Door Handle";
        handle.transform.SetParent(s.closedTent.transform.parent,true);
        var tent=s.closedTent.transform;
        handle.transform.position=tent.position-tent.forward*3.05f+tent.right*.3f+Vector3.up*.8f;
        handle.transform.localScale=Vector3.one*.12f;
        // A larger selection target, reachable from either side of the fabric.
        handle.GetComponent<SphereCollider>().radius=1.5f;
        Item(handle,q,CampfireQuestItem.Kind.Tent);
        EditorSceneManager.SaveScene(q.gameObject.scene);
    }
    public static void Audit()
    {
        EditorSceneManager.OpenScene(CampsiteProject.MainScene);
        foreach(var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            if(t.name.Contains("Tent") || t.name=="Axe" || t.name.Contains("Lantern") || t.name.Contains("Stump"))
            {
                Debug.Log($"SURVIVAL {t.name} pos={t.position} scale={t.lossyScale} rotation={t.eulerAngles}");
                foreach(var r in t.GetComponentsInChildren<Renderer>()) Debug.Log($"  R {r.name} bounds={r.bounds} local={r.localBounds}");
                foreach(var c in t.GetComponentsInChildren<Collider>()) Debug.Log($"  C {c.name} {c.GetType().Name} {c.bounds}");
            }
        var q=Object.FindAnyObjectByType<CampfireWoodQuest>();
        Debug.Log($"SURVIVAL fire={q.fire.position} wood={q.wood[0].position} size={q.wood[0].GetComponentInChildren<Renderer>().bounds}");
    }
    public static void CaptureTent()
    {
        EditorSceneManager.OpenScene(CampsiteProject.MainScene);
        var s=Object.FindAnyObjectByType<CampsiteSurvival>();
        s.closedTent.SetActive(false); s.openTent.SetActive(true);
        var bounds=s.openTent.GetComponentInChildren<Renderer>().bounds;
        var camera=new GameObject("Preview Camera").AddComponent<Camera>();
        camera.transform.position=bounds.center-s.openTent.transform.forward*5+Vector3.up*.2f;
        camera.transform.LookAt(bounds.center);
        var texture=new RenderTexture(1000,750,24); camera.targetTexture=texture;
        camera.Render(); RenderTexture.active=texture;
        var pixels=new Texture2D(1000,750,TextureFormat.RGB24,false);
        pixels.ReadPixels(new Rect(0,0,1000,750),0,0); pixels.Apply();
        System.IO.File.WriteAllBytes("/tmp/campsite-open-tent.png",pixels.EncodeToPNG());
        RenderTexture.active=null; camera.targetTexture=null;
        Object.DestroyImmediate(pixels); Object.DestroyImmediate(texture); Object.DestroyImmediate(camera.gameObject);
    }
}
