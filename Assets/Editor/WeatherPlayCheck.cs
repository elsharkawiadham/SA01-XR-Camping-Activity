using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class WeatherPlayCheck
{
    const string Key="Nature.WeatherCheck";
    static float started, stageTime, rainTime;
    static int moved;
    static BridgeWeatherSequence.Stage last;
    static WeatherPlayCheck() { EditorApplication.playModeStateChanged+=Changed; }
    [MenuItem("Tools/Nature Project/Test Full Weather Sequence")]
    static void Run()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || !Object.FindAnyObjectByType<BridgeWeatherSequence>()) return;
        File.WriteAllText("Temp/WeatherPlayCheck.txt","Full-duration weather integration test\n");
        SessionState.SetBool(Key,true); EditorApplication.isPlaying=true;
    }
    static void Changed(PlayModeStateChange state)
    {
        if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key,false))
        { Application.runInBackground=true; started=Time.time; moved=0; last=BridgeWeatherSequence.Stage.WaitingForCrossing; EditorApplication.update+=Tick; }
        if(state==PlayModeStateChange.ExitingPlayMode) { EditorApplication.update-=Tick; SessionState.SetBool(Key,false); }
    }
    static void Tick()
    {
        if(!Application.isPlaying) return;
        var w=Object.FindAnyObjectByType<BridgeWeatherSequence>(); if(!w) return;
        float elapsed=Time.time-started;
        if(elapsed>2 && moved==0) { Move(w,-1); moved=1; }
        else if(elapsed>3 && moved==1) { Move(w,1); moved=2; }
        if(last!=w.CurrentStage)
        {
            string line=$"{elapsed:F2}s: {w.CurrentStage}; emitting={w.rain.isEmitting}; strength={w.WeatherStrength:F2}; fireOff={w.FireExtinguished}\n";
            if(w.CurrentStage==BridgeWeatherSequence.Stage.Delay) stageTime=Time.time;
            if(w.CurrentStage==BridgeWeatherSequence.Stage.Raining)
            {
                line+=$"Delay correct: {Time.time-stageTime>=2.99f}; fire stopped: {w.bonfireParticles.All(p=>!p.isPlaying)&&w.bonfireLights.All(l=>!l.enabled)}\n";
                rainTime=Time.time;
            }
            if(w.CurrentStage==BridgeWeatherSequence.Stage.Clearing) line+=$"Rain duration: {Time.time-rainTime:F2}s (expected 20)\n";
            File.AppendAllText("Temp/WeatherPlayCheck.txt",line); last=w.CurrentStage;
        }
        if(w.CurrentStage==BridgeWeatherSequence.Stage.Raining && elapsed>12 && moved==2)
        { ScreenCapture.CaptureScreenshot("Temp/WeatherRain.png"); moved=3; }
        if(w.CurrentStage==BridgeWeatherSequence.Stage.Complete)
        {
            File.AppendAllText("Temp/WeatherPlayCheck.txt",$"PASS complete; sun={w.entrance.sunriseLight.intensity:F2}; cloudsActive={w.cloudField.gameObject.activeSelf}; rainPlaying={w.rain.isPlaying}; rainAudio={w.rainAudio.isPlaying}; voiceAssigned={w.flyingVoice.clip!=null}\n");
            EditorApplication.isPlaying=false;
        }
        else if(elapsed>50) { File.AppendAllText("Temp/WeatherPlayCheck.txt","FAIL timeout\n"); EditorApplication.isPlaying=false; }
    }
    static void Move(BridgeWeatherSequence w,float side)
    {
        var player=w.entrance.player; var cc=player.GetComponent<CharacterController>();
        bool enabled=cc && cc.enabled; if(cc) cc.enabled=false;
        var target=w.farBridgeEdge.position+w.farBridgeEdge.forward*side;
        target.y=player.Camera.transform.position.y;
        player.transform.position+=target-player.Camera.transform.position;
        if(cc) cc.enabled=enabled;
    }
}
