using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class CampsiteSurvivalCheck
{
    const string Key="Campsite.SurvivalCheck";
    static int step;
    static double deadline;
    static CampsiteSurvivalCheck()
    {
        EditorApplication.playModeStateChanged+=state=>
        {
            if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key,false))
            { step=0; deadline=EditorApplication.timeSinceStartup+90; EditorApplication.update+=Tick; }
        };
    }
    public static void Run()
    {
        EditorSceneManager.OpenScene(CampsiteProject.MainScene);
        SessionState.SetBool(Key,true); EditorApplication.isPlaying=true;
    }
    static void Check(bool ok,string text) { if(!ok) throw new Exception(text); Debug.Log("SURVIVAL CHECK PASS: "+text); }
    static void Set(object target,string field,object value)=>target.GetType().GetField(field,BindingFlags.NonPublic|BindingFlags.Instance).SetValue(target,value);
    static void Call(object target,string method)=>target.GetType().GetMethod(method,BindingFlags.NonPublic|BindingFlags.Instance).Invoke(target,null);
    static void Move(CampfireWoodQuest q,Vector3 p)
    {
        var rig=q.intro.entrance.player; var cc=rig.GetComponent<CharacterController>(); if(cc) cc.enabled=false;
        rig.transform.position+=p-rig.Camera.transform.position; Physics.SyncTransforms();
    }
    static void Finish(int result)
    {
        EditorApplication.update-=Tick; SessionState.SetBool(Key,false);
        if(Application.isBatchMode) EditorApplication.Exit(result); else EditorApplication.isPlaying=false;
    }
    static void Tick()
    {
        try
        {
            if(EditorApplication.timeSinceStartup>deadline) throw new Exception("Timeout");
            var q=UnityEngine.Object.FindAnyObjectByType<CampfireWoodQuest>(); if(!q) return;
            var s=q.survival;
            if(step==0)
            {
                q.intro.enabled=false; q.intro.entrance.StopAllCoroutines(); q.intro.entrance.enabled=false;
                q.intro.weather.StopAllCoroutines(); q.intro.weather.enabled=false;
                q.intro.entrance.parrotVoice.Stop(); q.intro.weather.flyingParrot.gameObject.SetActive(false);
                foreach(var p in q.intro.entrance.player.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.LocomotionProvider>()) p.enabled=false;
                var preview=q.intro.entrance.player.GetComponent<NatureDesktopPreview>(); if(preview) preview.enabled=false;
                Move(q,s.closedTent.transform.position+Vector3.up);
                Check(q.CurrentStage==CampfireWoodQuest.Stage.Waiting && q.Interact(s.closedTent.GetComponent<CampfireQuestItem>()),"Tent opens before quest starts");
                Check(s.TentOpen && s.openTent.activeSelf && !s.closedTent.activeSelf,"Open tent replaces closed collision mesh");
                Set(s,"lastTentToggle",-10f);
                Check(q.Interact(s.openTent.GetComponent<CampfireQuestItem>()) && !s.TentOpen,"Tent closes from inside");
                Call(s,"Update");
                Check(s.TentHintCount==1,"First tent opening gives crouch instruction once");
                q.intro.entrance.parrotVoice.Stop();
                foreach(var l in s.lanterns)
                {
                    var item=l.GetComponentInParent<CampfireQuestItem>(); Move(q,item.transform.position+Vector3.up);
                    Check(!l.enabled && q.Interact(item) && l.enabled,"Lantern switches on before quest");
                    Check(q.Interact(item) && !l.enabled,"Lantern switches off");
                }
                Set(q,"<CurrentStage>k__BackingField",CampfireWoodQuest.Stage.CollectWood);
                for(int i=0;i<3;i++)
                {
                    Move(q,q.wood[i].position+Vector3.up);
                    Check(q.Interact(q.wood[i].GetComponent<CampfireQuestItem>(),true),"Wood held "+i);
                    q.wood[i].position=q.fire.position+new Vector3(1.1f,1,0);
                    Check(q.ReleaseHeld(true) && q.wood[i].parent==q.fire,"Forgiving elevated snap on release "+i);
                }
                Check(q.DepositedCount==3,"Exactly three initial deposits");
                Set(q,"speechPending",false); q.intro.entrance.parrotVoice.Stop();
                q.backpackContents.SetActive(true); Move(q,q.tool.position+Vector3.up);
                Check(q.Interact(q.tool.GetComponent<CampfireQuestItem>(),false),"Lighter held");
                q.tool.position=q.fire.position+Vector3.up;
                Check(q.TryIgnite() && s.FireLit,"Initial ignition starts survival"); q.ReleaseHeld(false);
                Move(q,s.axe.transform.position+Vector3.up);
                Check(q.Interact(s.axe,true),"Axe can be held");
                s.axe.transform.position+=s.choppingBlock.bounds.center-s.axeHead.position;
                Check(s.TryCut(),"First axe cut"); Check(!s.TryCut(),"Contact cooldown blocks repeated frame cuts");
                Set(s,"lastCut",-10f); Check(s.TryCut(),"Second cut");
                Set(s,"lastCut",-10f); Check(s.TryCut(),"Third cut creates fuel");
                var fuel=UnityEngine.Object.FindObjectsByType<CampfireQuestItem>().Single(i=>i.kind==CampfireQuestItem.Kind.FuelWood);
                q.ReleaseHeld(true); Move(q,fuel.transform.position+Vector3.up);
                Check(q.Interact(fuel,true),"Chopped wood can be grabbed");
                fuel.transform.position=q.fire.position+Vector3.up;
                float before=s.Fuel; Check(q.ReleaseHeld(true) && s.Fuel>before,"Chopped wood refuels on release");
                Check(!s.AddFuel(),"Full fire rejects fuel instead of wasting logs");
                Set(s,"litAt",Time.time-359); Call(s,"Update"); Check(!s.NightStarted,"No sunset before six minutes");
                Set(s,"litAt",Time.time-360); Call(s,"Update"); Check(s.NightStarted,"Sunset starts at six minutes");
                Set(s,"sunsetAt",Time.time-s.sunsetDuration-1); Call(s,"Update");
                Check(RenderSettings.ambientLight.maxColorComponent>0 && RenderSettings.reflectionIntensity>0,"Night retains dim ambient and sky reflection light");
                Check(UnityEngine.Object.FindObjectsByType<Light>().Where(l=>l.type==LightType.Directional).All(l=>!l.enabled),"Sun is off at night");
                Check(q.intro.entrance.parrotVoice.clip==s.nightSpeech,"Night voice plays once at darkness");
                Set(s,"<Fuel>k__BackingField",0f); step=1;
            }
            else if(step==1)
            {
                Check(!s.FireLit && q.intro.weather.bonfireLights.All(l=>!l.enabled),"Empty fire extinguishes");
                Check(!q.TryIgnite(),"Cannot ignite without holding lighter");
                Check(s.AddFuel() && !s.FireLit && s.CanRelight,"Fuel added to cold fire requires relighting");
                Move(q,q.tool.position+Vector3.up); Check(q.Interact(q.tool.GetComponent<CampfireQuestItem>(),false),"Lighter recovered");
                q.tool.position=q.fire.position+Vector3.up;
                Check(q.TryIgnite() && s.FireLit,"Cold fire can be relit without restarting night timer");
                Check(s.NightStarted,"Night persists after relighting");
                if(SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null) CaptureNight(q,s);
                Debug.Log("SURVIVAL CHECK: PASS"); Finish(0);
            }
        }
        catch(Exception error) { Debug.LogException(error); Finish(1); }
    }
    static void CaptureNight(CampfireWoodQuest q,CampsiteSurvival s)
    {
        foreach(var canvas in UnityEngine.Object.FindObjectsByType<Canvas>()) canvas.enabled=false;
        foreach(var renderer in q.intro.entrance.player.GetComponentsInChildren<Renderer>()) renderer.enabled=false;
        foreach(var p in q.intro.weather.bonfireParticles) p.Simulate(.5f,true,false);
        var camera=new GameObject("Night QA Camera").AddComponent<Camera>();
        camera.transform.position=q.fire.position+new Vector3(3,2,3);
        camera.transform.LookAt(q.fire.position+new Vector3(-1,.5f,0));
        var rt=new RenderTexture(1000,750,24); camera.targetTexture=rt;
        var pixels=new Texture2D(1000,750,TextureFormat.RGB24,false);
        for(int view=0;view<2;view++)
        {
            if(view==1)
                foreach(var light in s.lanterns)
                {
                    var item=light.GetComponentInParent<CampfireQuestItem>(); Move(q,item.transform.position+Vector3.up); q.Interact(item);
                }
            camera.Render(); RenderTexture.active=rt;
            pixels.ReadPixels(new Rect(0,0,1000,750),0,0); pixels.Apply();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(System.IO.Path.GetTempPath(),"campsite-night-"+view+".png"),pixels.EncodeToPNG());
        }
        RenderTexture.active=null; camera.targetTexture=null;
        UnityEngine.Object.DestroyImmediate(pixels); UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(camera.gameObject);
    }
}
