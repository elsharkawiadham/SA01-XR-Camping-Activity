using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class LogStoryPlayCheck
{
    const string Key="Nature.LogStoryCheck";
    static int step;
    static float start,mark;
    static GameObject obstruction;
    static LogStoryPlayCheck() { EditorApplication.playModeStateChanged+=Changed; }
    [MenuItem("Tools/Nature Project/Test Log Prompt And One Shot Story")]
    static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || !Object.FindAnyObjectByType<LogJumpPrompt>()) return;
        File.WriteAllText("Temp/LogStoryCheck.txt","Log proximity / one-shot story / UI occlusion test\n");
        SessionState.SetBool(Key,true); EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key,false))
        { Application.runInBackground=true; start=Time.time; step=0; EditorApplication.update+=Tick; }
        if(state==PlayModeStateChange.ExitingPlayMode) { EditorApplication.update-=Tick; SessionState.SetBool(Key,false); }
    }
    static void Log(string value)=>File.AppendAllText("Temp/LogStoryCheck.txt",value+"\n");
    static void Tick()
    {
        if(!Application.isPlaying) return;
        var p=Object.FindAnyObjectByType<LogJumpPrompt>(); if(!p) return;
        var e=p.entrance; var w=p.weather; float t=Time.time;
        if(step==0 && e.WelcomePlayed && !e.parrotVoice.isPlaying)
        {
            Log($"Welcome count={e.WelcomePlayCount}; jump before logs={p.PlayCount}; clip={e.questJumpPrompt.name}");
            var preview=e.player.GetComponent<NatureDesktopPreview>(); if(preview) preview.enabled=false;
            Move(e,p.logs[0].GetComponentInChildren<Collider>().bounds.center+Vector3.right*0.2f); mark=t; step++;
        }
        else if(step==1 && p.HasPlayed)
        {
            Log($"Log approach played={p.PlayCount}; audioPlaying={e.parrotVoice.isPlaying}");
            obstruction=GameObject.CreatePrimitive(PrimitiveType.Cube); obstruction.name="Temporary UI occlusion test";
            obstruction.transform.SetParent(e.player.Camera.transform,false); obstruction.transform.localPosition=Vector3.forward*0.7f;
            obstruction.transform.localScale=new Vector3(3,3,0.08f); Object.Destroy(obstruction.GetComponent<Collider>());
            mark=t; step++;
        }
        else if(step==2 && t-mark>0.4f) { ScreenCapture.CaptureScreenshot("Temp/DialogueOcclusionTest.png"); mark=t; step++; }
        else if(step==3 && t-mark>0.2f) { Object.Destroy(obstruction); step++; }
        else if(step==4 && !e.parrotVoice.isPlaying)
        { Move(e,p.logs[p.logs.Length-1].GetComponentInChildren<Collider>().bounds.center); mark=t; step++; }
        else if(step==5 && t-mark>1)
        { Log("Repeat log visit still one="+(p.PlayCount==1)); Cross(e,w,-1); mark=t; step++; }
        else if(step==6 && t-mark>0.3f) { Cross(e,w,1); step++; }
        else if(step==7 && w.CurrentStage==BridgeWeatherSequence.Stage.Complete)
        { Cross(e,w,-1); mark=t; step++; }
        else if(step==8 && t-mark>0.3f) { Cross(e,w,1); mark=t; step++; }
        else if(step==9 && t-mark>4)
        {
            Log($"Final counts: welcome={e.WelcomePlayCount}, rain={w.StormPlayCount}, log={p.PlayCount}; rain state={w.CurrentStage}");
            Log(e.WelcomePlayCount==1 && w.StormPlayCount==1 && p.PlayCount==1?"PASS":"FAIL one-shot count");
            EditorApplication.isPlaying=false;
        }
        if(t-start>110) { Log("FAIL timeout at step "+step); EditorApplication.isPlaying=false; }
    }
    static void Cross(BridgeEntranceSequence e,BridgeWeatherSequence w,float side) { var pos=w.farBridgeEdge.position+w.farBridgeEdge.forward*side; pos.y=e.player.transform.position.y; Move(e,pos); }
    static void Move(BridgeEntranceSequence e,Vector3 target)
    { var cc=e.player.GetComponent<CharacterController>(); bool enabled=cc && cc.enabled; if(cc) cc.enabled=false; e.player.transform.position=target; if(cc) cc.enabled=enabled; Physics.SyncTransforms(); }
}
