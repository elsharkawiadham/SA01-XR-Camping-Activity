using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class CampfireWoodQuest : MonoBehaviour
{
    public enum Stage { Waiting, CollectWood, BringWood, FindTool, LightFire, Complete }
    public BonfireStorySequence intro;
    public Transform leftHand,rightHand,stack,backpack,fire,tool;
    public Transform[] wood;
    public GameObject backpackContents;
    public Text counter,instruction;
    public GameObject hud;
    public AudioClip collectedSpeech;
    public Stage CurrentStage {get;private set;}
    public int CollectedCount {get;private set;}
    public bool HasTool {get;private set;}
    public int CollectionSpeechCount {get;private set;}
    bool[] picked=new bool[3];
    bool speechPending,triggerWasPressed;
    readonly Queue<CampfireQuestItem> pending=new Queue<CampfireQuestItem>();
    void Awake() { hud.SetActive(false); backpackContents.SetActive(false); }
    public void Request(CampfireQuestItem item) { if(item) pending.Enqueue(item); }
    void Update()
    {
        if(CurrentStage==Stage.Waiting && intro.HasStarted) { CurrentStage=Stage.CollectWood; hud.SetActive(true); }
        if(speechPending && !intro.entrance.parrotVoice.isPlaying)
        {
            speechPending=false; CollectionSpeechCount++;
            intro.entrance.parrotVoice.clip=collectedSpeech; intro.entrance.parrotVoice.Play();
        }
        // Mouse fallback uses the same proximity-checked actions; no desktop hints are displayed.
        if(!CampsiteXRInput.Tracked && Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame)
        {
            var ray=intro.entrance.player.Camera.ScreenPointToRay(Mouse.current.position.ReadValue());
            if(Physics.Raycast(ray,out var hit,3,~0,QueryTriggerInteraction.Ignore))
            { var item=hit.collider.GetComponentInParent<CampfireQuestItem>(); if(item) Request(item); }
        }
        bool pressed=CampsiteXRInput.Value(false,"trigger")>.5f;
        if(pressed && !triggerWasPressed) TryIgnite(); triggerWasPressed=pressed;
        RefreshHud();
    }
    void LateUpdate() { while(pending.Count>0) Interact(pending.Dequeue()); }
    public bool Interact(CampfireQuestItem item)
    {
        if(!item || CurrentStage==Stage.Waiting || CurrentStage==Stage.Complete) return false;
        if(Vector3.Distance(intro.entrance.player.Camera.transform.position,item.transform.position)>3) return false;
        if(item.kind==CampfireQuestItem.Kind.Wood)
        {
            int i=item.index; if(CurrentStage!=Stage.CollectWood || i<0 || i>=3 || picked[i]) return false;
            picked[i]=true; DisablePickup(item); var piece=wood[i]; piece.SetParent(stack,true);
            piece.localPosition=new Vector3(0,0.075f*CollectedCount,0); piece.localRotation=Quaternion.Euler(0,CollectedCount%2==0?0:10,0);
            CollectedCount++;
            if(CollectedCount==3) { CurrentStage=Stage.BringWood; speechPending=true; }
        }
        else if(item.kind==CampfireQuestItem.Kind.Bonfire && CurrentStage==Stage.BringWood)
        {
            for(int i=0;i<3;i++) { wood[i].SetParent(fire,true); wood[i].position=fire.position+new Vector3((i-1)*0.08f,0.15f+i*0.045f,0); }
            CurrentStage=Stage.FindTool;
        }
        else if(item.kind==CampfireQuestItem.Kind.Backpack && CurrentStage==Stage.FindTool)
        {
            var bag=backpack.GetComponent<ShoulderBackpack>();
            if(bag && !bag.Dropped) return false;
            backpackContents.SetActive(true);
        }
        else if(item.kind==CampfireQuestItem.Kind.Lighter && CurrentStage==Stage.FindTool && backpackContents.activeSelf)
        {
            DisablePickup(item); HasTool=true; tool.SetParent(rightHand,true); tool.localPosition=new Vector3(0,0.035f,0.07f); tool.localRotation=Quaternion.identity;
            CurrentStage=Stage.LightFire;
        }
        else if(item.kind==CampfireQuestItem.Kind.Bonfire && CurrentStage==Stage.LightFire)
        {
            // Desktop clicks stand in for holding the lighter next to the fire. XR uses the trigger near the fire.
            if(CampsiteXRInput.Tracked) return false;
            return Ignite();
        }
        else return false;
        RefreshHud(); return true;
    }
    public bool TryIgnite()
    {
        if(!HasTool || CurrentStage!=Stage.LightFire || Vector3.Distance(tool.position,fire.position+Vector3.up*0.25f)>0.75f) return false;
        return Ignite();
    }
    bool Ignite()
    {
        foreach(var p in intro.weather.bonfireParticles) p.Play();
        foreach(var l in intro.weather.bonfireLights) l.enabled=true;
        foreach(var a in intro.weather.bonfireAudio) a.Play();
        CurrentStage=Stage.Complete; RefreshHud(); return true;
    }
    static void DisablePickup(CampfireQuestItem item)
    {
        item.GetComponent<XRSimpleInteractable>().enabled=false;
        foreach(var c in item.GetComponentsInChildren<Collider>()) c.enabled=false;
        var body=item.GetComponent<Rigidbody>(); if(body) { body.isKinematic=true; body.detectCollisions=false; }
    }
    void RefreshHud()
    {
        counter.text=CurrentStage==Stage.Complete?"CAMPFIRE RESTORED":$"WOOD  •  {3-CollectedCount} LEFT";
        instruction.text=CurrentStage switch
        {
            Stage.CollectWood=>"Pick up 3 marked pieces\nPoint or reach, then squeeze grip",
            Stage.BringWood=>"Return to the bonfire\nSelect it to place your wood",
            Stage.FindTool=>backpackContents.activeSelf?"Take the lighter from the backpack":(backpack.GetComponent<ShoulderBackpack>() is ShoulderBackpack bag && !bag.Dropped?"Grip near your right shoulder\nto drop your backpack":"Open the backpack on the ground"),
            Stage.LightFire=>"Hold the lighter near the wood\nand press the right trigger",
            Stage.Complete=>"Well done! Enjoy the warm fire.",
            _=>""
        };
    }
}
