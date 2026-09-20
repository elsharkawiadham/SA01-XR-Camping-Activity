using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
public static class MacXRSetup
{
 [MenuItem("Tools/Nature Project/Repair Firewood Voice Reference")]
 static void RepairVoice() {
    if(EditorApplication.isPlayingOrWillChangePlaymode) return;
    var q=Object.FindAnyObjectByType<CampfireWoodQuest>();
    var clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Scene1/Audio/ParrotFireWoodRequest.mp3");
    if(!q || !clip) return;
    q.intro.firewoodPrompt=clip;
    Object.FindAnyObjectByType<ParrotGuidePresentation>().firewoodPrompt=clip;
    var collected=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Scene1/Audio/ParrotWoodCollected.mp3");
    if(collected) { q.collectedSpeech=collected; Object.FindAnyObjectByType<ParrotGuidePresentation>().woodCollectedPrompt=collected; }
    EditorSceneManager.MarkSceneDirty(q.gameObject.scene); EditorSceneManager.SaveScene(q.gameObject.scene);
 }
 [MenuItem("Tools/Nature Project/Set Human Hands And Mac Simulator")]
 public static void Build() {
    if(EditorApplication.isPlayingOrWillChangePlaymode) return;
    var q=Object.FindAnyObjectByType<CampfireWoodQuest>(); if(!q || Object.FindAnyObjectByType<MacXRPreview>()) return;
    Directory.CreateDirectory("Backups"); File.Copy(q.gameObject.scene.path,"Backups/BeforeMacSimulator-"+System.DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity");
    var skin=Material("Human Skin",new Color(.63f,.39f,.26f)); var sleeve=Material("Hiking Sleeves",new Color(.13f,.22f,.18f));
    foreach(var hand in new[]{q.leftHand,q.rightHand}) {
        foreach(Transform child in hand) if(child!=q.stack) child.gameObject.SetActive(false);
        bool left=hand==q.leftHand;
        var model=Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Samples/XR Hands/1.8.1/HandVisualizer/Models/{(left?"Left":"Right")}Hand.fbx"),hand);
        model.name="Human Hand | Rigged"; model.transform.localPosition=Vector3.zero; model.transform.localRotation=Quaternion.identity;
        foreach(var r in model.GetComponentsInChildren<Renderer>()) r.sharedMaterial=skin;
        var motion=hand.gameObject.AddComponent<HumanHandMotion>(); motion.pose=hand.GetComponent<ControllerHandVisual>(); motion.quest=q; motion.model=model.transform;
        motion.forearm=Part("Forearm",hand.parent,PrimitiveType.Capsule,skin); motion.upperArm=Part("Sleeve",hand.parent,PrimitiveType.Capsule,sleeve);
    }
    q.backpack.gameObject.AddComponent<ShoulderBackpack>().quest=q;
    var preview=new GameObject("Mac Simulation | Editor Only").AddComponent<MacXRPreview>(); preview.transform.SetParent(q.intro.entrance.player.transform.parent,false); preview.quest=q;
    preview.simulatorPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Samples/XR Interaction Toolkit/3.6.0/XR Device Simulator/XR Device Simulator.prefab");
    var cam=new GameObject("Third Person Observer",typeof(Camera)); cam.transform.SetParent(preview.transform,false); preview.observer=cam.GetComponent<Camera>(); preview.observer.CopyFrom(q.intro.entrance.player.Camera); preview.observer.enabled=false; preview.observer.depth=10; preview.observer.cullingMask &= ~(1<<5);
    preview.observerBody=new GameObject("Observer Body | Placeholder"); preview.observerBody.transform.SetParent(q.intro.entrance.player.transform,false);
    var torso=Part("Jacket",preview.observerBody.transform,PrimitiveType.Capsule,sleeve); torso.localPosition=new Vector3(0,1.15f,0); torso.localScale=new Vector3(.38f,.32f,.24f);
    var head=Part("Head",preview.observerBody.transform,PrimitiveType.Sphere,skin); head.localPosition=new Vector3(0,1.65f,0); head.localScale=new Vector3(.17f,.23f,.20f);
    foreach(float x in new[]{-.10f,.10f}) { var leg=Part("Trousers",preview.observerBody.transform,PrimitiveType.Capsule,sleeve); leg.localPosition=new Vector3(x,.45f,0); leg.localScale=new Vector3(.14f,.43f,.16f); }
    preview.observerBody.SetActive(false);
    EditorSceneManager.MarkSceneDirty(q.gameObject.scene); EditorSceneManager.SaveScene(q.gameObject.scene); AssetDatabase.SaveAssets();
    File.WriteAllText("Temp/MacXRSetup.txt","Rigged human hand meshes, grip curl, moving arms, editor simulator, shoulder backpack and optional observer configured.\n");
 }
 static Transform Part(string name,Transform parent,PrimitiveType type,Material material) {
    var g=GameObject.CreatePrimitive(type); g.name=name; Object.DestroyImmediate(g.GetComponent<Collider>()); g.transform.SetParent(parent,false); g.GetComponent<Renderer>().sharedMaterial=material; return g.transform;
 }
 static Material Material(string name,Color color) {
    string path="Assets/Scene1/Materials/"+name+".mat"; var m=AssetDatabase.LoadAssetAtPath<Material>(path); if(m) return m;
    m=new Material(Shader.Find("Universal Render Pipeline/Lit")); m.color=color; AssetDatabase.CreateAsset(m,path); return m;
 }
}
