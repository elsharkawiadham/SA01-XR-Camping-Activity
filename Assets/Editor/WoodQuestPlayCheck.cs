using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[InitializeOnLoad]
public static class WoodQuestPlayCheck
{
    const string Key="Nature.WoodCheck";
    static int step,index,failures,stepsBefore;
    static float start,mark;
    static GameObject platform;
    static WoodQuestPlayCheck() { EditorApplication.playModeStateChanged+=Changed; }
    [MenuItem("Tools/Nature Project/Test Wood Quest And Footsteps")]
    static void Run() { if(EditorApplication.isPlayingOrWillChangePlaymode) return; File.WriteAllText("Temp/WoodQuestCheck.txt","Full wood quest and footsteps integration\n"); SessionState.SetBool(Key,true); EditorApplication.isPlaying=true; }
    static void Changed(PlayModeStateChange s)
    {
        if(s==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key,false)) { start=Time.time; step=index=failures=0; Application.runInBackground=true; EditorApplication.update+=Tick; }
        if(s==PlayModeStateChange.ExitingPlayMode) { EditorApplication.update-=Tick; SessionState.SetBool(Key,false); }
    }
    static void Check(string label,bool ok) { File.AppendAllText("Temp/WoodQuestCheck.txt",label+": "+ok+"\n"); if(!ok) failures++; }
    static void Move(CampfireWoodQuest q,Vector3 p) { var rig=q.intro.entrance.player; var cc=rig.GetComponent<CharacterController>(); if(cc) cc.enabled=false; rig.transform.position=p; Physics.SyncTransforms(); }
    static void Select(CampfireQuestItem item) { item.GetComponent<XRSimpleInteractable>().selectEntered.Invoke(new SelectEnterEventArgs()); }
    static void Tick()
    {
        if(!Application.isPlaying) return;
        var q=Object.FindAnyObjectByType<CampfireWoodQuest>(); if(!q) return;
        var e=q.intro.entrance; var w=q.intro.weather; var footsteps=e.player.GetComponent<SurfaceFootsteps>(); float t=Time.time;
        if(step==0 && t-start>1)
        {
            e.player.GetComponent<NatureDesktopPreview>().enabled=false; w.enabled=false;
            foreach(var provider in e.player.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.LocomotionProvider>(true)) provider.enabled=false;
            platform=GameObject.CreatePrimitive(PrimitiveType.Cube); platform.transform.position=new Vector3(500,99.5f,500); platform.transform.localScale=new Vector3(40,1,40);
            Move(q,new Vector3(500,100.03f,500)); stepsBefore=footsteps.StepCount; mark=t; step++;
        }
        else if(step==1 && t-mark>0.1f) { Move(q,e.player.transform.position+Vector3.right*.12f); if(++index==25) { Check("Grass footsteps",footsteps.StepCount>stepsBefore && footsteps.LastSurface=="Grass"); platform.AddComponent<BridgeFootstepSurface>(); index=0; stepsBefore=footsteps.StepCount; step++; } mark=t; }
        else if(step==2 && t-mark>0.1f) { Move(q,e.player.transform.position+Vector3.right*.12f); if(++index==25) { Check("Wood footsteps",footsteps.StepCount>stepsBefore && footsteps.LastSurface=="Wood"); stepsBefore=footsteps.StepCount; Move(q,e.player.transform.position+Vector3.right*5); step++; } mark=t; }
        else if(step==3 && t-mark>.2f)
        {
            Check("Teleport has no step burst",footsteps.StepCount==stepsBefore); Check("Source and six clips",footsteps.source && footsteps.source.enabled && footsteps.grass.All(c=>c) && footsteps.wood.All(c=>c));
            Object.Destroy(platform); Move(q,w.farBridgeEdge.position-w.farBridgeEdge.forward); w.enabled=true; mark=t; step++;
        }
        else if(step==4 && t-mark>.3f) { Move(q,w.farBridgeEdge.position+w.farBridgeEdge.forward); step++; }
        else if(step==5 && w.CurrentStage==BridgeWeatherSequence.Stage.Complete) { Move(q,q.fire.position+Vector3.back*2); step++; }
        else if(step==6 && q.CurrentStage==CampfireWoodQuest.Stage.CollectWood && !e.parrotVoice.isPlaying)
        { Check("Backpack locked before wood",!q.Interact(q.backpack.GetComponent<CampfireQuestItem>())); index=0; step++; mark=t; }
        else if(step==7 && t-mark>.3f)
        {
            if(index<3) { Move(q,q.wood[index].position+Vector3.back*.5f); Select(q.wood[index].GetComponent<CampfireQuestItem>()); index++; mark=t; }
            else { Check("Three wood stacked",q.CollectedCount==3 && q.wood.All(p=>p.parent==q.stack)); Check("Counter zero",q.counter.text.Contains("0 LEFT")); Check("Duplicate rejected",!q.Interact(q.wood[0].GetComponent<CampfireQuestItem>())); ScreenCapture.CaptureScreenshot("Temp/WoodInHands.png"); step++; }
        }
        else if(step==8 && q.CollectionSpeechCount==1 && !e.parrotVoice.isPlaying)
        { Check("Collected parrot once",q.CollectionSpeechCount==1); Move(q,q.fire.position+Vector3.back); Select(q.fire.GetComponentInChildren<CampfireQuestItem>()); mark=t; step++; }
        else if(step==9 && t-mark>.3f)
        { Check("Wood deposited",q.CurrentStage==CampfireWoodQuest.Stage.FindTool && q.wood.All(p=>p.parent==q.fire)); var bag=q.backpack.GetComponent<ShoulderBackpack>(); if(bag) bag.Drop(); mark=t; step++; }
        else if(step==10 && t-mark>1.2f)
        { Move(q,q.backpack.position+Vector3.back*.5f); q.Interact(q.backpack.GetComponent<CampfireQuestItem>()); Check("Backpack reveals lighter",q.backpackContents.activeSelf); Select(q.tool.GetComponent<CampfireQuestItem>()); mark=t; step++; }
        else if(step==11 && t-mark>.3f)
        { Check("Lighter held right",q.HasTool && q.tool.parent==q.rightHand); q.tool.position=q.fire.position+Vector3.up*5; Check("Ignition rejected far away",!q.TryIgnite()); q.tool.position=q.fire.position+Vector3.up*.25f; Check("Ignition near wood",q.TryIgnite()); Check("Fire playing",w.bonfireParticles.All(p=>p.isPlaying)); Check("Quest complete",q.CurrentStage==CampfireWoodQuest.Stage.Complete); Check("Welcome rain intro once",e.WelcomePlayCount==1 && w.StormPlayCount==1 && q.intro.PlayCount==1); File.AppendAllText("Temp/WoodQuestCheck.txt",failures==0?"PASS\n":"FAIL\n"); EditorApplication.isPlaying=false; }
        if(t-start>90) { File.AppendAllText("Temp/WoodQuestCheck.txt",$"FAIL timeout step {step}; quest={q.CurrentStage}; intro={q.intro.HasStarted}; voice={e.parrotVoice.isPlaying}; clip={e.parrotVoice.clip}; camera offset={e.player.Camera.transform.position-q.fire.position}; weather={w.CurrentStage}; transitioning={e.Transitioning}\n"); EditorApplication.isPlaying=false; }
    }
}
