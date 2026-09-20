using UnityEngine;
using Unity.XR.CoreUtils;

/// <summary>Distance-based footsteps; teleports never produce a burst of steps.</summary>
public class SurfaceFootsteps : MonoBehaviour
{
    public XROrigin player;
    public AudioSource source;
    public AudioClip[] grass, wood;
    public float stride = 0.85f;
    Vector3 previous;
    float travelled;
    int step;
    public int StepCount { get; private set; }
    public string LastSurface { get; private set; }
    void Start() { previous = player.Camera.transform.position; }
    void Update()
    {
        var current = player.Camera.transform.position;
        float distance = Vector3.Distance(new Vector3(current.x, 0, current.z), new Vector3(previous.x, 0, previous.z));
        previous = current;
        if (distance > 1.2f) { travelled = 0; return; }
        // Probe at the feet, independently of headset/floor-offset calibration, and ignore the rig/carrying hand.
        var feet=new Vector3(current.x,player.transform.position.y,current.z);
        var hits=Physics.RaycastAll(feet+Vector3.up*0.3f,Vector3.down,0.65f,~LayerMask.GetMask("Ignore Raycast"),QueryTriggerInteraction.Ignore);
        System.Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
        RaycastHit hit=default; bool grounded=false;
        foreach(var candidate in hits)
            if(!candidate.transform.IsChildOf(player.transform) && candidate.normal.y>0.4f) { hit=candidate; grounded=true; break; }
        if(!grounded) { travelled=0; return; }
        travelled += distance;
        if (travelled < stride) return;
        travelled %= stride;
        var clips = hit.collider.GetComponentInParent<BridgeFootstepSurface>() ? wood : grass;
        LastSurface=hit.collider.GetComponentInParent<BridgeFootstepSurface>()?"Wood":"Grass";
        if (clips.Length == 0) return;
        source.pitch = Random.Range(0.94f, 1.06f);
        source.PlayOneShot(clips[step++ % clips.Length], 0.65f);
        StepCount++;
    }
}
