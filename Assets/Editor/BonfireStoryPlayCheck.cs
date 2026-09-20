using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class BonfireStoryPlayCheck
{
    const string Key="Nature.BonfireCheck";
    static int step;
    static float start,mark;
    static BonfireStoryPlayCheck() { EditorApplication.playModeStateChanged+=Changed; }
    [MenuItem("Tools/Nature Project/Test Small Bonfire And Scene Three")]
    static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || !Object.FindAnyObjectByType<BonfireStorySequence>()) return;
        File.WriteAllText("Temp/BonfireStoryCheck.txt","Full weather -> bonfire approach integration check\n");
        SessionState.SetBool(Key,true); EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key,false))
        { Application.runInBackground=true; start=Time.time; step=0; EditorApplication.update+=Tick; }
        if(state==PlayModeStateChange.ExitingPlayMode) { EditorApplication.update-=Tick; SessionState.SetBool(Key,false); }
    }
    static void Log(string line)=>File.AppendAllText("Temp/BonfireStoryCheck.txt",line+"\n");
    static void Tick()
    {
        if(!Application.isPlaying) return;
        var s=Object.FindAnyObjectByType<BonfireStorySequence>(); if(!s) return;
        var e=s.entrance; var w=s.weather; float t=Time.time;
        if(step==0 && t-start>1)
        {
            w.enabled=false;
            e.player.GetComponent<NatureDesktopPreview>().enabled=false;
            Move(e,s.campfire.position+Vector3.back*2);
            e.player.Camera.transform.LookAt(s.campfire.position+Vector3.up*0.3f);
            mark=t; step++;
        }
        else if(step==1 && t-mark>8)
        {
            Log("No scene 3 before rain: "+!s.HasStarted);
            foreach(var p in w.bonfireParticles) Log($"{p.name}: alive={p.particleCount}, cap={p.main.maxParticles}, sizeMax={p.main.startSize.constantMax:F3}");
            ScreenCapture.CaptureScreenshot("Temp/SmallBonfire.png"); mark=t; step++;
        }
        else if(step==2 && t-mark>0.4f)
        { Move(e,w.farBridgeEdge.position-w.farBridgeEdge.forward); w.enabled=true; mark=t; step++; }
        else if(step==3 && t-mark>0.4f)
        { Move(e,w.farBridgeEdge.position+w.farBridgeEdge.forward); mark=t; step++; }
        else if(step==4 && w.CurrentStage==BridgeWeatherSequence.Stage.Complete)
        {
            Log("Fire extinguished after full rain: "+(w.FireExtinguished && w.bonfireParticles.All(p=>!p.isPlaying)));
            Move(e,s.campfire.position+Vector3.back*2); e.player.Camera.transform.LookAt(s.campfire.position+Vector3.up*0.3f);
            mark=t; step++;
        }
        else if(step==5 && s.HasStarted)
        { Log($"Scene 3 count={s.PlayCount}; audio playing={e.parrotVoice.isPlaying}; clip={e.parrotVoice.clip.name}"); mark=t; step++; }
        else if(step==6 && t-mark>1)
        { ScreenCapture.CaptureScreenshot("Temp/SceneThreePrompt.png"); step++; }
        else if(step==7 && !e.parrotVoice.isPlaying)
        { Move(e,s.campfire.position+Vector3.back*6); mark=t; step++; }
        else if(step==8 && t-mark>0.5f)
        { Move(e,s.campfire.position+Vector3.back*2); mark=t; step++; }
        else if(step==9 && t-mark>2)
        { Log("Repeat approach does not replay: "+(s.PlayCount==1)); Log(s.PlayCount==1?"PASS":"FAIL"); EditorApplication.isPlaying=false; }
        if(t-start>100) { Log("FAIL timeout, step "+step); EditorApplication.isPlaying=false; }
    }
    static void Move(BridgeEntranceSequence e,Vector3 target)
    { var cc=e.player.GetComponent<CharacterController>(); bool was=cc && cc.enabled; if(cc) cc.enabled=false; e.player.transform.position=target; if(cc) cc.enabled=was; Physics.SyncTransforms(); }
}
