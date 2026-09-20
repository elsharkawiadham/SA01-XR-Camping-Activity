using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

[InitializeOnLoad]
public static class QuestGuideUIPlayCheck
{
    const string Key="QuestGuideUITest";
    static float start;
    static int step;
    static QuestGuideUIPlayCheck() { EditorApplication.playModeStateChanged+=Changed; }
    [MenuItem("Tools/Nature Project/Test Quest Guide UI")]
    static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || !Object.FindAnyObjectByType<ParrotGuidePresentation>()) return;
        File.WriteAllText("Temp/QuestGuideUITest.txt","Quest UI editor integration check (not hardware verification)\n");
        SessionState.SetBool(Key,true); EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key,false))
        { Application.runInBackground=true; start=Time.time; step=0; EditorApplication.update+=Tick; }
        if(state==PlayModeStateChange.ExitingPlayMode) { EditorApplication.update-=Tick; SessionState.SetBool(Key,false); }
    }
    static void Log(string text)=>File.AppendAllText("Temp/QuestGuideUITest.txt",text+"\n");
    static void Tick()
    {
        var g=Object.FindAnyObjectByType<ParrotGuidePresentation>(); if(!g || !Application.isPlaying) return;
        var h=Object.FindAnyObjectByType<QuestControlsHelp>(); float t=Time.time-start;
        var pointer=new PointerEventData(EventSystem.current){pointerId=42};
        if(t>5 && step==0)
        { Log($"Welcome: bird={g.welcomeBird.gameObject.activeSelf}, speech={g.entrance.parrotVoice.isPlaying}, caption={g.caption.text}, font={g.caption.fontSize}"); ScreenCapture.CaptureScreenshot("Temp/QuestWelcome.png"); step++; }
        else if(t>7 && step==1)
        { ExecuteEvents.Execute(h.gameObject,pointer,ExecuteEvents.pointerEnterHandler); Log("Hover opens: "+h.IsOpen); step++; }
        else if(t>8 && step==2)
        { ScreenCapture.CaptureScreenshot("Temp/QuestHelp.png"); ExecuteEvents.Execute(h.gameObject,pointer,ExecuteEvents.pointerExitHandler); step++; }
        else if(t>9 && step==3)
        { Log("Pointer exit closes: "+!h.IsOpen); h.toggle.onClick.Invoke(); step++; }
        else if(t>10 && step==4)
        { Log("Pinned stays open: "+h.IsOpen); h.toggle.onClick.Invoke(); step++; }
        else if(t>11 && step==5)
        { Log("Unpin closes: "+!h.IsOpen); Move(g.weather,-1); step++; }
        else if(t>12 && step==6) { Move(g.weather,1); step++; }
        else if(t>20 && step==7)
        { Log($"Rain caption: {g.caption.text}; visible={g.card.gameObject.activeSelf}; weather={g.weather.CurrentStage}"); ScreenCapture.CaptureScreenshot("Temp/QuestRainUI.png"); step++; }
        else if(step==8 && g.weather.CurrentStage==BridgeWeatherSequence.Stage.Complete)
        { Log("PASS weather still completes with redesigned UI."); EditorApplication.isPlaying=false; }
        else if(t>55) { Log("FAIL timeout"); EditorApplication.isPlaying=false; }
    }
    static void Move(BridgeWeatherSequence w,float side)
    {
        var player=w.entrance.player; var cc=player.GetComponent<CharacterController>(); bool was=cc && cc.enabled;
        if(cc) cc.enabled=false; var target=w.farBridgeEdge.position+w.farBridgeEdge.forward*side;
        target.y=player.Camera.transform.position.y; player.transform.position+=target-player.Camera.transform.position;
        if(cc) cc.enabled=was;
    }
}
