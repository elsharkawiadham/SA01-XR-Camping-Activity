using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class InteractionRepairCheck
{
    public static void Apply()
    {
        EditorSceneManager.OpenScene(CampsiteProject.MainScene);
        var q=Object.FindAnyObjectByType<CampfireWoodQuest>();
        var rig=q.intro.entrance.player;
        if(!rig.GetComponent<CampsiteCrouch>()) rig.gameObject.AddComponent<CampsiteCrouch>();
        q.survival.tentSpeech=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Scene1/Audio/ParrotTentCrouch.wav");
        q.survival.cutSound=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Scene1/Audio/WoodStep1.wav");
        if(!q.survival.tentSpeech) throw new System.Exception("Missing crouch voice clip");
        EditorSceneManager.SaveScene(q.gameObject.scene);
    }
    public static void Audit()
    {
        EditorSceneManager.OpenScene(CampsiteProject.MainScene);
        var q=Object.FindAnyObjectByType<CampfireWoodQuest>();
        foreach(var r in q.fire.GetComponentsInChildren<Renderer>()) Debug.Log($"REPAIR FIRE {r.name} {r.bounds}");
        foreach(var hand in new[]{q.leftHand,q.rightHand})
        {
            Debug.Log($"REPAIR HAND {hand.name} scale {hand.lossyScale}");
            foreach(var t in hand.GetComponentsInChildren<Transform>()) if(t.name.Contains("Index") || t.name.Contains("Wrist")) Debug.Log($"REPAIR JOINT {t.name} pos={t.localPosition} rot={t.localEulerAngles}");
        }
        var a=q.survival.axe.transform;
        Debug.Log($"REPAIR AXE {a.lossyScale} head local={a.InverseTransformPoint(q.survival.axeHead.position)}");
        var rig=q.intro.entrance.player;
        foreach(var b in rig.GetComponentsInChildren<MonoBehaviour>()) if(b) Debug.Log("RIG "+b.GetType().FullName);
    }
}
