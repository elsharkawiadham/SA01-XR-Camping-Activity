using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Run with -batchmode -executeMethod BackpackInteractionCheck.Run (without -quit).
[InitializeOnLoad]
public static class BackpackInteractionCheck
{
    const string Key="Nature.BackpackInteractionCheck";
    static int step;
    static float started, depositedAt;
    static BackpackInteractionCheck()
    {
        EditorApplication.playModeStateChanged+=state=>
        {
            if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key,false))
            { step=0; started=Time.time; EditorApplication.update+=Tick; }
        };
    }
    [MenuItem("Tools/Nature Project/Test Backpack Hint And Lighter Release")]
    public static void Run()
    {
        EditorSceneManager.OpenScene("Assets/NightParkDigitalTwin.unity");
        SessionState.SetBool(Key,true);
        EditorApplication.isPlaying=true;
    }
    static void Check(bool condition,string message)
    {
        if(!condition) throw new Exception(message);
        Debug.Log("BACKPACK CHECK PASS: "+message);
    }
    static void Set(object target,string name,object value)=>target.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(target,value);
    static void Move(CampfireWoodQuest q,Vector3 position)
    {
        var rig=q.intro.entrance.player;
        var capsule=rig.GetComponent<CharacterController>();
        if(capsule) capsule.enabled=false;
        rig.transform.position+=position-rig.Camera.transform.position;
        Physics.SyncTransforms();
    }
    static void Finish(int code)
    {
        EditorApplication.update-=Tick;
        SessionState.SetBool(Key,false);
        if(Application.isBatchMode) EditorApplication.Exit(code);
        else EditorApplication.isPlaying=false;
    }
    static void Tick()
    {
        try
        {
            if(Time.time-started>60) throw new Exception("Interaction check timed out");
            var q=UnityEngine.Object.FindAnyObjectByType<CampfireWoodQuest>();
            if(!q) return;
            var bag=q.backpack.GetComponent<ShoulderBackpack>();
            var guide=UnityEngine.Object.FindAnyObjectByType<ParrotGuidePresentation>();
            if(step==0)
            {
                q.intro.enabled=false; q.intro.entrance.enabled=false; q.intro.weather.enabled=false;
                q.intro.entrance.parrotVoice.Stop();
                q.intro.weather.flyingParrot.gameObject.SetActive(false);
                foreach(var behaviour in q.intro.entrance.player.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Locomotion.LocomotionProvider>()) behaviour.enabled=false;
                var preview=q.intro.entrance.player.GetComponent<NatureDesktopPreview>();
                if(preview) preview.enabled=false;
                Set(q,"<CurrentStage>k__BackingField",CampfireWoodQuest.Stage.CollectWood);
                Move(q,q.wood[0].position+Vector3.up);
                // Reproduce room-scale tracking: origin is not beneath the headset.
                var rig=q.intro.entrance.player;
                var floor=rig.CameraFloorOffsetObject.transform;
                rig.transform.position+=Vector3.right*20;
                floor.position-=Vector3.right*20;
                Physics.SyncTransforms();
                Check(q.Interact(q.wood[0].GetComponent<CampfireQuestItem>(),true),"First wood pickup accepted");
                Check(bag.Dropping,"First wood pickup drops backpack");
                // No physical grip is held by this scripted test while the bag animates.
                q.enabled=false;
                step=1;
            }
            else if(step==1 && bag.Dropped)
            {
                Check(Vector3.Distance(bag.transform.position,q.intro.entrance.player.Camera.transform.position)<3,"Backpack lands beside actual headset, not distant XR origin");
                for(int i=0;i<q.wood.Length;i++)
                {
                    if(i>0)
                    {
                        Move(q,q.wood[i].position+Vector3.up);
                        Check(q.Interact(q.wood[i].GetComponent<CampfireQuestItem>(),true),"Wood pickup "+i);
                    }
                    q.wood[i].position=q.fire.position+Vector3.up*.25f;
                    Check(q.ReleaseHeld(true),"Wood deposited on release "+i);
                }
                Check(q.DepositedCount==3 && q.CurrentStage==CampfireWoodQuest.Stage.FindTool,"Third stick starts lighter stage");
                Set(q,"speechPending",false);
                q.intro.entrance.parrotVoice.Stop();
                q.enabled=true;
                depositedAt=Time.time; step=2;
            }
            else if(step==2)
            {
                bool shown=(bool)typeof(CampfireWoodQuest).GetField("backpackHintShown",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(q);
                if(Time.time-depositedAt<29.9f && shown) throw new Exception("Hint appeared before 30 seconds");
                if(Time.time-depositedAt<30.2f) return;
                Check(shown && guide.caption.text.Contains("lighter") && guide.welcomeBird.gameObject.activeSelf,"Parrot and lighter caption appear after 30 seconds");
                Move(q,q.backpack.position+Vector3.up);
                Check(q.Interact(q.backpack.GetComponent<CampfireQuestItem>()),"Backpack opens");
                Check(q.backpackContents.activeSelf,"Lighter revealed");
                for(int hand=0;hand<2;hand++)
                {
                    Move(q,q.tool.position+Vector3.up);
                    Check(q.Interact(q.tool.GetComponent<CampfireQuestItem>(),hand==0),"Lighter pickup hand "+hand);
                    q.UpdateGrip(hand==0,0);
                    Check(!q.HasTool && !q.IsHolding(hand==0) && !q.tool.GetComponent<Rigidbody>().isKinematic,"Lighter released with physics hand "+hand);
                    Check(q.tool.GetComponent<Collider>().enabled,"Released lighter remains pickable");
                }
                // Replay the pre-hint stage and verify opening cancels an expired timer.
                Set(q,"<CurrentStage>k__BackingField",CampfireWoodQuest.Stage.FindTool);
                Set(q,"backpackHintShown",false);
                Set(q,"backpackHintAt",Time.time-1);
                q.backpackContents.SetActive(false);
                Move(q,q.backpack.position+Vector3.up);
                Check(q.Interact(q.backpack.GetComponent<CampfireQuestItem>()),"Opening before hint update accepted");
                step=3;
            }
            else if(step==3)
            {
                Check(!(bool)typeof(CampfireWoodQuest).GetField("backpackHintShown",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(q),"Opening backpack cancels pending hint");
                Check(!guide.caption.text.Contains("Open your backpack"),"Opening dismisses visible hint");
                Debug.Log("BACKPACK INTERACTION CHECK: PASS"); Finish(0);
            }
        }
        catch(Exception error) { Debug.LogException(error); Finish(1); }
    }
}
