using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

[InitializeOnLoad]
public static class MacPreviewPlayCheck
{
 const string Key="Nature.MacPreviewCheck";
 static int step,fail; static float start,mark;
 static MacPreviewPlayCheck() { EditorApplication.playModeStateChanged+=Changed; }
 [MenuItem("Tools/Nature Project/Test Mac Simulator And Backpack")]
 static void Run() { if(EditorApplication.isPlayingOrWillChangePlaymode) return; SessionState.SetBool(Key,true); File.WriteAllText("Temp/MacPreviewCheck.txt","Mac simulation check\n"); EditorApplication.isPlaying=true; }
 static void Changed(PlayModeStateChange s) {
 if(s==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key,false)) { step=fail=0; start=Time.time; Application.runInBackground=true; EditorApplication.update+=Tick; }
 if(s==PlayModeStateChange.ExitingPlayMode) { SessionState.SetBool(Key,false); EditorApplication.update-=Tick; }
 }
 static void Check(string label,bool ok) { File.AppendAllText("Temp/MacPreviewCheck.txt",label+": "+ok+"\n"); if(!ok) fail++; }
 static void Tick() {
 var preview=Object.FindAnyObjectByType<MacXRPreview>(); if(!preview) return;
 var q=preview.quest; var bag=q.backpack.GetComponent<ShoulderBackpack>();
 if(step==0 && Time.time-start>3) {
 Check("Simulated HMD and two controllers",InputSystem.GetDevice<XRHMD>()!=null && XRController.leftHand!=null && XRController.rightHand!=null);
 Check("Desktop movement disabled",!q.intro.entrance.player.GetComponent<NatureDesktopPreview>().enabled);
 Check("Two rigged human hands",Object.FindObjectsByType<HumanHandMotion>().All(h=>h.model.GetComponentInChildren<SkinnedMeshRenderer>()));
 Check("Backpack initially hidden",q.backpack.GetComponentsInChildren<Renderer>().All(r=>!r.enabled));
 Check("Backpack drop accepted",bag.Drop()); mark=Time.time; step++;
 } else if(step==1 && Time.time-mark>1.5f) {
 Check("Bag grounded and visible",bag.Dropped && q.backpack.GetComponentsInChildren<Renderer>().All(r=>r.enabled));
 Check("No repeated drop",!bag.Drop()); Check("Contents remain closed",!q.backpackContents.activeSelf);
 preview.SetThirdPerson(true); mark=Time.time; step++;
 } else if(step==2 && Time.time-mark>5) {
 Check("Observer camera active",preview.observer.enabled && !q.intro.entrance.player.Camera.enabled); preview.SetThirdPerson(false); mark=Time.time; step++;
 } else if(step==3 && Time.time-mark>5) {
 Check("First person restored",!preview.observer.enabled && q.intro.entrance.player.Camera.enabled); File.AppendAllText("Temp/MacPreviewCheck.txt",fail==0?"PASS\n":"FAIL\n"); EditorApplication.isPlaying=false;
 }
 }
}
