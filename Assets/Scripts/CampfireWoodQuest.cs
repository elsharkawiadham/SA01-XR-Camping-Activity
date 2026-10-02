using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

// Quest pickups use the selecting hand, a palm grip pose, and physical release.
[DefaultExecutionOrder(200)]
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
    public int DepositedCount {get;private set;}
    public CampsiteSurvival survival;
    public float placementRadius=1.25f;
    public float placementHeight=1.5f;
    bool[] picked, deposited;
    bool speechPending,triggerWasPressed;
    float backpackHintAt=float.PositiveInfinity;
    bool backpackHintShown;
    ParrotGuidePresentation guide;
    readonly CampfireQuestItem[] held=new CampfireQuestItem[2];
    readonly Vector3[] previousPosition=new Vector3[2], velocity=new Vector3[2];
    readonly float[] releaseAfter=new float[2];
    readonly Queue<(CampfireQuestItem item,bool left)> pending=new Queue<(CampfireQuestItem,bool)>();
    readonly HashSet<CampfireQuestItem> placedWood=new HashSet<CampfireQuestItem>();
    readonly List<CampfireQuestItem> releasedWood=new List<CampfireQuestItem>();
    void Awake()
    {
        picked=new bool[wood.Length]; deposited=new bool[wood.Length];
        hud.SetActive(false); backpackContents.SetActive(false);
        for(int i=0;i<2;i++) previousPosition[i]=Hand(i).position;
        foreach(var piece in wood) PrepareBody(piece);
        PrepareBody(tool);
        guide=FindAnyObjectByType<ParrotGuidePresentation>();
    }
    public void PrepareBody(Transform item)
    {
        var body=item.GetComponent<Rigidbody>();
        if(!body) body=item.gameObject.AddComponent<Rigidbody>();
        body.isKinematic=true; body.useGravity=true;
        body.interpolation=RigidbodyInterpolation.Interpolate;
        body.mass=item==tool?.15f:.6f;
        // Dropped items collide with the environment, not the player's locomotion capsule.
        foreach(var c in item.GetComponentsInChildren<Collider>())
            foreach(var playerCollider in intro.entrance.player.GetComponentsInChildren<Collider>(true))
                Physics.IgnoreCollision(c,playerCollider);
    }
    Transform Hand(int slot)=>slot==0?leftHand:rightHand;
    public bool IsHolding(bool left)=>held[left?0:1];
    public float GripCurl(bool left)=>held[left?0:1] ? (held[left?0:1].kind==CampfireQuestItem.Kind.Wood?.55f:.85f) : 0;
    public bool IsHeld(CampfireQuestItem item)=>held[0]==item || held[1]==item;
    public bool SelectingLeft(Transform interactor)
    {
        var pose=leftHand.GetComponent<ControllerHandVisual>();
        return interactor && pose && (interactor==pose.controller || interactor.IsChildOf(pose.controller));
    }
    public void Request(CampfireQuestItem item) { Request(item,item && item.kind==CampfireQuestItem.Kind.Wood); }
    public void Request(CampfireQuestItem item,bool left) { if(item) pending.Enqueue((item,left)); }
    void Update()
    {
        if(CurrentStage==Stage.Waiting && intro.HasStarted) { CurrentStage=Stage.CollectWood; hud.SetActive(true); }
        if(CurrentStage==Stage.FindTool && !backpackContents.activeSelf && !backpackHintShown && Time.time>=backpackHintAt
            && !intro.entrance.parrotVoice.isPlaying && !intro.weather.flyingParrot.gameObject.activeSelf && guide)
        {
            guide.ShowBackpackHint(); backpackHintShown=true;
        }
        if(speechPending && !intro.entrance.parrotVoice.isPlaying)
        {
            speechPending=false; CollectionSpeechCount++;
            intro.entrance.parrotVoice.clip=collectedSpeech; intro.entrance.parrotVoice.Play();
        }
        if(CampsiteXRInput.Tracked)
            for(int i=0;i<2;i++) if(held[i] && Time.unscaledTime>=releaseAfter[i]) UpdateGrip(i==0,CampsiteXRInput.Grip(i==0));
        if(!CampsiteXRInput.Tracked)
        {
            if(Keyboard.current!=null && Keyboard.current.gKey.wasPressedThisFrame) { ReleaseHeld(true); ReleaseHeld(false); }
            if(Mouse.current!=null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                var ray=intro.entrance.player.Camera.ScreenPointToRay(Mouse.current.position.ReadValue());
                if(Physics.Raycast(ray,out var hit,3,~0,QueryTriggerInteraction.Ignore))
                { var item=hit.collider.GetComponentInParent<CampfireQuestItem>(); if(item) Request(item); }
            }
        }
        bool toolLeft=held[0] && held[0].transform==tool;
        bool pressed=CampsiteXRInput.Value(toolLeft,"trigger")>.5f;
        if(pressed && !triggerWasPressed) TryIgnite(); triggerWasPressed=pressed;
        RefreshHud();
    }
    void LateUpdate()
    {
        for(int i=0;i<2;i++)
        {
            if(Time.unscaledDeltaTime>0) velocity[i]=Vector3.Lerp(velocity[i],Vector3.ClampMagnitude((Hand(i).position-previousPosition[i])/Time.unscaledDeltaTime,5),.5f);
            previousPosition[i]=Hand(i).position;
        }
        while(pending.Count>0) { var request=pending.Dequeue(); Interact(request.item,request.left); }
        for(int i=releasedWood.Count-1;i>=0;i--)
        {
            var item=releasedWood[i];
            if(!item || IsHeld(item) || placedWood.Contains(item)) { releasedWood.RemoveAt(i); continue; }
            if(NearFire(item.transform.position) && PlaceWood(item)) releasedWood.RemoveAt(i);
        }
    }
    public void UpdateGrip(bool left,float grip) { if(grip<.25f) ReleaseHeld(left); }
    public bool Interact(CampfireQuestItem item)=>Interact(item,item && item.kind==CampfireQuestItem.Kind.Wood);
    public bool Interact(CampfireQuestItem item,bool left)
    {
        if(!item || IsHeld(item)) return false;
        var head=intro.entrance.player.Camera.transform.position;
        float distance=Vector3.Distance(head,item.transform.position);
        if(item.kind==CampfireQuestItem.Kind.Tent || item.kind==CampfireQuestItem.Kind.Lantern || item.kind==CampfireQuestItem.Kind.ChopTarget)
            foreach(var c in item.GetComponentsInChildren<Collider>()) if(c.enabled) distance=Mathf.Min(distance,Vector3.Distance(head,c.bounds.ClosestPoint(head)));
        if(distance>3) return false;
        if(survival && survival.Interact(item)) return true;
        if(item.kind==CampfireQuestItem.Kind.Axe)
        {
            if(held[left?0:1]) return false;
            Hold(item,left); return true;
        }
        if(CurrentStage==Stage.Waiting) return false;
        if(item.kind==CampfireQuestItem.Kind.Wood || item.kind==CampfireQuestItem.Kind.FuelWood)
        {
            int i=item.index;
            if(placedWood.Contains(item) || held[left?0:1]) return false;
            Hold(item,left);
            var bag=backpack.GetComponent<ShoulderBackpack>();
            if(bag) bag.Drop();
            if(item.kind==CampfireQuestItem.Kind.Wood && i>=0 && i<wood.Length && !picked[i])
            { picked[i]=true; CollectedCount++; if(CollectedCount==wood.Length && DepositedCount<wood.Length) { CurrentStage=Stage.BringWood; speechPending=true; } }
        }
        else if(item.kind==CampfireQuestItem.Kind.Bonfire && (CurrentStage==Stage.CollectWood || CurrentStage==Stage.BringWood))
        {
            bool placed=false;
            for(int i=0;i<2;i++) if(held[i] && IsWood(held[i])) { Deposit(i); placed=true; }
            if(!placed) return false;
        }
        else if(item.kind==CampfireQuestItem.Kind.Backpack && CurrentStage==Stage.FindTool)
        {
            var bag=backpack.GetComponent<ShoulderBackpack>(); if(bag && !bag.Dropped) return false;
            backpackContents.SetActive(true);
            backpackHintAt=float.PositiveInfinity;
            if(guide) guide.HideBackpackHint();
        }
        else if(item.kind==CampfireQuestItem.Kind.Lighter && (CurrentStage==Stage.FindTool || CurrentStage==Stage.LightFire || CurrentStage==Stage.Complete) && backpackContents.activeSelf)
        {
            if(held[left?0:1]) return false;
            Hold(item,left); HasTool=true;
            if(CurrentStage!=Stage.Complete) CurrentStage=Stage.LightFire;
        }
        else if(item.kind==CampfireQuestItem.Kind.Bonfire && CurrentStage==Stage.LightFire)
        {
            if(CampsiteXRInput.Tracked || !HasTool) return false;
            return Ignite();
        }
        else return false;
        RefreshHud(); return true;
    }
    void Hold(CampfireQuestItem item,bool left)
    {
        int slot=left?0:1; held[slot]=item; releaseAfter[slot]=Time.unscaledTime+.15f;
        SetPickupPhysics(item,false);
        item.transform.SetParent(Hand(slot),true);
        // The hand model's palm is ~3.2 cm behind the controller origin;
        // negative Y is the finger/palm side, positive Y is the back of the hand.
        item.transform.localPosition=item.kind==CampfireQuestItem.Kind.Wood ? new Vector3(0,-.033f,-.018f) : new Vector3(0,-.026f,-.018f);
        item.transform.localRotation=item.kind==CampfireQuestItem.Kind.Wood ? Quaternion.identity : Quaternion.Euler(0,0,left?-90:90);
        if(item.kind==CampfireQuestItem.Kind.FuelWood) item.transform.localRotation=Quaternion.identity;
        if(item.kind==CampfireQuestItem.Kind.Axe)
        {
            item.transform.localScale=Vector3.one*.12f;
            item.transform.localRotation=Quaternion.Euler(45,0,0);
            // Grip the lower handle, not the imported model's centre pivot.
            item.transform.localPosition=new Vector3(0,-.035f,.025f)-item.transform.localRotation*(new Vector3(0,-1.1f,0)*.12f);
        }
    }
    public bool ReleaseHeld(bool left)
    {
        int slot=left?0:1; var item=held[slot]; if(!item) return false;
        if(IsWood(item) && NearFire(item.transform.position) && PlaceWood(item))
        { held[slot]=null; RefreshHud(); return true; }
        held[slot]=null; item.transform.SetParent(null,true);
        SetPickupPhysics(item,true);
        item.GetComponent<Rigidbody>().linearVelocity=velocity[slot];
        if(item.transform==tool) HasTool=false;
        if(IsWood(item) && !releasedWood.Contains(item)) releasedWood.Add(item);
        RefreshHud(); return true;
    }
    public bool NearFire(Vector3 point)
    {
        var offset=point-(fire.position+Vector3.up*.25f);
        return Mathf.Abs(offset.y)<=placementHeight && new Vector2(offset.x,offset.z).sqrMagnitude<=placementRadius*placementRadius;
    }
    void Deposit(int slot)
    {
        if(PlaceWood(held[slot])) held[slot]=null;
    }
    static bool IsWood(CampfireQuestItem item)=>item.kind==CampfireQuestItem.Kind.Wood || item.kind==CampfireQuestItem.Kind.FuelWood;
    bool PlaceWood(CampfireQuestItem item)
    {
        if(!item || placedWood.Contains(item) || CurrentStage==Stage.Waiting) return false;
        if(DepositedCount>=wood.Length)
        {
            if(!survival || !survival.AddFuel()) return false;
            placedWood.Add(item); item.transform.SetParent(null,true); Destroy(item.gameObject); return true;
        }
        placedWood.Add(item);
        if(item.kind==CampfireQuestItem.Kind.Wood && item.index>=0 && item.index<deposited.Length) deposited[item.index]=true;
        item.transform.SetParent(fire,true);
        item.transform.position=fire.position+new Vector3((DepositedCount-1)*.08f,.15f+DepositedCount*.045f,0);
        item.transform.rotation=Quaternion.Euler(0,DepositedCount%2==0?0:10,0);
        SetPickupPhysics(item,false);
        DepositedCount++;
        if(DepositedCount==wood.Length)
        {
            CurrentStage=Stage.FindTool;
            backpackHintAt=Time.time+30f;
            speechPending=false;
        }
        return true;
    }
    static void SetPickupPhysics(CampfireQuestItem item,bool dropped)
    {
        item.GetComponent<XRSimpleInteractable>().enabled=dropped;
        foreach(var c in item.GetComponentsInChildren<Collider>()) c.enabled=dropped;
        var body=item.GetComponent<Rigidbody>();
        if(!body.isKinematic) { body.linearVelocity=Vector3.zero; body.angularVelocity=Vector3.zero; }
        body.isKinematic=!dropped; body.detectCollisions=dropped; body.useGravity=true;
        body.collisionDetectionMode=dropped?CollisionDetectionMode.ContinuousDynamic:CollisionDetectionMode.Discrete;
    }
    public bool TryIgnite()
    {
        if(!HasTool || (CurrentStage!=Stage.LightFire && !(CurrentStage==Stage.Complete && survival && survival.CanRelight)) || !NearFire(tool.position)) return false;
        return Ignite();
    }
    bool Ignite()
    {
        foreach(var p in intro.weather.bonfireParticles) p.Play();
        foreach(var l in intro.weather.bonfireLights) l.enabled=true;
        foreach(var a in intro.weather.bonfireAudio) a.Play();
        if(survival) survival.OnIgnited();
        CurrentStage=Stage.Complete; RefreshHud(); return true;
    }
    void RefreshHud()
    {
        bool holdingAxe=survival && IsHeld(survival.axe);
        hud.SetActive(CurrentStage!=Stage.Waiting || holdingAxe);
        counter.text=CurrentStage==Stage.Complete && survival ? survival.FireStatus : CurrentStage==Stage.Complete?"CAMPFIRE RESTORED":$"WOOD AT FIRE  •  {DepositedCount}/{wood.Length}";
        instruction.text=CurrentStage switch
        {
            Stage.CollectWood or Stage.BringWood=>"Hold grip to carry • Release to drop\nBring each piece to the bonfire",
            Stage.FindTool=>backpackContents.activeSelf?"Hold grip to take the lighter":(backpack.GetComponent<ShoulderBackpack>() is ShoulderBackpack bag && !bag.Dropped?"Grip near your right shoulder\nto drop your backpack":"Open the backpack on the ground"),
            Stage.LightFire=>HasTool?"Hold the lighter near the wood\nPress that hand's trigger to light":"Pick up the dropped lighter\nHold grip to carry it",
            Stage.Complete=>survival ? survival.Instruction : "Well done! Enjoy the warm fire.",
            _=>""
        };
        if(holdingAxe) instruction.text=survival.AxeInstruction;
    }
}
