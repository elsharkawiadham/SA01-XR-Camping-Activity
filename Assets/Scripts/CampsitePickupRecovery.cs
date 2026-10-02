using UnityEngine;

// Return essential loose tools/fuel if they fall through terrain or leave the campsite.
public class CampsitePickupRecovery : MonoBehaviour
{
    CampfireWoodQuest quest;
    CampfireQuestItem item;
    Vector3 home;
    Quaternion rotation;
    public void Initialize(CampfireWoodQuest owner,Vector3 safePosition)
    { quest=owner; item=GetComponent<CampfireQuestItem>(); home=safePosition; rotation=transform.rotation; }
    void Update()
    {
        if(!quest || !item || quest.IsHeld(item) || transform.IsChildOf(quest.fire)) return;
        if(transform.position.y>=home.y-3 && Vector3.Distance(transform.position,home)<30) return;
        transform.SetPositionAndRotation(home,rotation);
        var body=GetComponent<Rigidbody>();
        if(body && !body.isKinematic) { body.linearVelocity=Vector3.zero; body.angularVelocity=Vector3.zero; }
    }
}
