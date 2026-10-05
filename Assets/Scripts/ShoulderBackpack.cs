using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public class ShoulderBackpack : MonoBehaviour
{
    public CampfireWoodQuest quest;
    public bool Dropped {get;private set;}
    public bool Dropping {get;private set;}
    Renderer[] visuals; Collider[] colliders;
    bool gripBefore;
    bool dropRequested;
    float retryAt;
    void Awake() {
        visuals=GetComponentsInChildren<Renderer>(true); colliders=GetComponentsInChildren<Collider>(true);
        foreach(var r in visuals) r.enabled=false;
        foreach(var c in colliders) c.enabled=false;
    }
    void Update() {
        if(Dropped || Dropping) return;
        if(dropRequested && Time.time>=retryAt) { Drop(); return; }
        var head=quest.intro.entrance.player.Camera.transform;
        var shoulder=head.position+Quaternion.Euler(0,head.eulerAngles.y,0)*new Vector3(.22f,-.25f,-.18f);
        bool grip=CampsiteXRInput.Grip(false)>.6f;
        if(grip && !gripBefore && Vector3.Distance(quest.rightHand.position,shoulder)<.32f) Drop();
        gripBefore=grip;
#if UNITY_EDITOR
        if(Keyboard.current!=null && Keyboard.current.pKey.wasPressedThisFrame) Drop();
#endif
    }
    public bool Drop() {
        if(Dropped || Dropping) return false;
        dropRequested=true; retryAt=Time.time+.25f;
        var head=quest.intro.entrance.player.Camera.transform;
        var forward=Vector3.ProjectOnPlane(head.forward,Vector3.up).normalized;
        if(forward.sqrMagnitude<.01f) forward=Vector3.forward;
        // Room-scale movement can put the headset far from the XR origin.
        // Search beneath the actual player, with nearby alternatives for obstacles.
        foreach(var offset in new[]{forward*.85f,forward*.5f+head.right*.5f,forward*.5f-head.right*.5f,Vector3.zero})
        {
            var hit=Physics.RaycastAll(head.position+offset+Vector3.up*.5f,Vector3.down,8,~0,QueryTriggerInteraction.Ignore)
                .Where(h=>!h.transform.IsChildOf(quest.intro.entrance.player.transform) && !h.transform.IsChildOf(transform)
                    && !h.collider.GetComponentInParent<CampfireQuestItem>() && h.normal.y>.7f)
                .OrderBy(h=>h.distance).FirstOrDefault();
            if(!hit.collider) continue;
            dropRequested=false;
            StartCoroutine(DropTo(head.position-head.forward*.15f+head.right*.2f-Vector3.up*.3f,hit.point)); return true;
        }
        return false;
    }
    IEnumerator DropTo(Vector3 start,Vector3 floor) {
        Dropping=true; foreach(var r in visuals) r.enabled=true;
        transform.position=floor; var bounds=visuals[0].bounds; foreach(var r in visuals) bounds.Encapsulate(r.bounds);
        var end=floor+Vector3.up*(floor.y-bounds.min.y+.015f);
        for(float t=0;t<1;t+=Time.deltaTime/0.8f) { transform.position=Vector3.Lerp(start,end,t)+Vector3.up*Mathf.Sin(t*Mathf.PI)*.15f; yield return null; }
        transform.position=end; foreach(var c in colliders) c.enabled=true;
        var finalBounds=visuals[0].bounds; foreach(var r in visuals) finalBounds.Encapsulate(r.bounds);
        quest.backpackContents.transform.position=new Vector3(finalBounds.center.x,finalBounds.max.y+.07f,finalBounds.center.z);
        Dropping=false; Dropped=true;
    }
}
