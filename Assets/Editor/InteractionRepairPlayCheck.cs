using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class InteractionRepairPlayCheck
{
    const string Key="Campsite.RepairCheck";
    static bool ran;
    static InteractionRepairPlayCheck()
    {
        EditorApplication.playModeStateChanged+=s=>
        { if(s==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Key,false)) {ran=false; EditorApplication.update+=Tick;} };
    }
    public static void Run() { EditorSceneManager.OpenScene(CampsiteProject.MainScene); SessionState.SetBool(Key,true); EditorApplication.isPlaying=true; }
    static void Check(bool ok,string text) { if(!ok) throw new Exception(text); Debug.Log("REPAIR PASS: "+text); }
    static void Set(object o,string name,object v)=>o.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(o,v);
    static void Move(CampfireWoodQuest q,Vector3 p)
    { var rig=q.intro.entrance.player; rig.GetComponent<CharacterController>().enabled=false; rig.transform.position+=p-rig.Camera.transform.position; Physics.SyncTransforms(); }
    static void Tick()
    {
        if(ran) return; ran=true;
        int result=0;
        try
        {
            var q=UnityEngine.Object.FindAnyObjectByType<CampfireWoodQuest>(); var s=q.survival; var rig=q.intro.entrance.player;
            q.intro.enabled=false; q.intro.entrance.StopAllCoroutines(); q.intro.entrance.enabled=false;
            q.intro.weather.StopAllCoroutines(); q.intro.weather.enabled=false;
            q.intro.entrance.parrotVoice.Stop();
            Set(q,"<CurrentStage>k__BackingField",CampfireWoodQuest.Stage.CollectWood);
            // Reproduce the reported case: all three initial pieces came from chopping.
            for(int i=0;i<3;i++)
            {
                var go=UnityEngine.Object.Instantiate(s.fuelPrefab,s.woodSpawn.position,Quaternion.identity);
                var item=go.GetComponent<CampfireQuestItem>(); item.quest=q; item.kind=CampfireQuestItem.Kind.FuelWood;
                q.PrepareBody(item.transform); Move(q,item.transform.position+Vector3.up);
                Check(q.Interact(item,i%2==0),"Chopped log accepted before first ignition "+i);
                item.transform.position=q.fire.position+new Vector3(1,i==2?2:1,0);
                Check(q.ReleaseHeld(i%2==0),"Chopped log releases "+i);
                if(i==2)
                {
                    Check(item.transform.parent!=q.fire,"Wood above snap area initially falls freely");
                    item.transform.position=q.fire.position+Vector3.up;
                    typeof(CampfireWoodQuest).GetMethod("LateUpdate",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(q,null);
                }
                Check(item.transform.parent==q.fire,"Chopped log snaps into initial stack "+i);
                Check(!q.Interact(item),"Deposited log cannot count twice");
            }
            Check(q.DepositedCount==3 && q.CurrentStage==CampfireWoodQuest.Stage.FindTool,"Chopped wood unlocks backpack/lighter stage");
            q.backpackContents.SetActive(true); Move(q,q.tool.position+Vector3.up);
            Check(q.Interact(q.tool.GetComponent<CampfireQuestItem>(),false),"Lighter is available after chopped wood");
            q.tool.position=q.fire.position+Vector3.up*.5f; Check(q.TryIgnite(),"First fire can ignite with chopped wood"); q.ReleaseHeld(false);
            Move(q,s.axe.transform.position+Vector3.up); Check(q.Interact(s.axe,true),"Axe can be grabbed");
            var grip=s.axe.transform.TransformPoint(new Vector3(0,-1.1f,0));
            Check(Vector3.Distance(grip,q.leftHand.TransformPoint(new Vector3(0,-.035f,.025f)))<.002f,"Lower handle anchor sits in palm");
            Check(Mathf.Abs(s.axe.transform.lossyScale.x-.12f)<.001f,"Axe size stays bounded");
            s.axe.transform.position+=s.choppingBlock.bounds.center+Vector3.up*.45f-s.axeHead.position;
            Check(s.TryCut(),"Accessible chop accepts nearby axe"); Check(!s.TryCut(),"Holding input does not spam chops");
            q.ReleaseHeld(true);
            var crouch=rig.GetComponent<CampsiteCrouch>();
            Move(q,new Vector3(1000,100,1000));
            rig.CameraFloorOffsetObject.transform.localPosition=Vector3.zero;
            rig.Camera.transform.localPosition=Vector3.up*1.7f;
            Check(crouch.SetCrouched(true),"Crouch toggles on"); crouch.UpdateHeight(1);
            Check(Mathf.Abs(rig.CameraInOriginSpaceHeight-.85f)<.01f && rig.GetComponent<CharacterController>().height<.9f,"Camera and collision capsule both crouch");
            var roof=GameObject.CreatePrimitive(PrimitiveType.Cube); roof.transform.position=rig.transform.TransformPoint(new Vector3(0,1.3f,0)); roof.transform.localScale=new Vector3(3,.1f,3); Physics.SyncTransforms();
            Check(!crouch.SetCrouched(false) && crouch.IsCrouched,"Standing blocked beneath roof");
            UnityEngine.Object.DestroyImmediate(roof); Physics.SyncTransforms();
            Check(crouch.SetCrouched(false),"Standing allowed outside"); crouch.UpdateHeight(1);
            Check(Mathf.Abs(rig.CameraInOriginSpaceHeight-1.7f)<.01f,"Standing height restored without drift");
            Debug.Log("INTERACTION REPAIR CHECK: PASS");
        }
        catch(Exception e) { Debug.LogException(e); result=1; }
        SessionState.SetBool(Key,false); EditorApplication.update-=Tick; EditorApplication.Exit(result);
    }
}
