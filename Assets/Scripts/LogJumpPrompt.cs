using UnityEngine;

/// <summary>One reminder per scene visit, shared by the named Log and Log1 obstacles.</summary>
public class LogJumpPrompt : MonoBehaviour
{
    public BridgeEntranceSequence entrance;
    public BridgeWeatherSequence weather;
    public Transform[] logs;
    public float approachDistance=1.1f;
    public bool HasPlayed { get; private set; }
    public int PlayCount { get; private set; }
    void Update()
    {
        if(HasPlayed || !entrance.WelcomePlayed || entrance.parrotVoice.isPlaying || entrance.Transitioning) return;
        if(weather && (weather.CurrentStage==BridgeWeatherSequence.Stage.Delay || weather.flyingParrot.gameObject.activeSelf)) return;
        var point=entrance.player.transform.position+Vector3.up*0.6f;
        foreach(var log in logs)
        {
            if(!log || !log.gameObject.activeInHierarchy) continue;
            foreach(var collider in log.GetComponentsInChildren<Collider>())
            {
                Vector3 closest=collider is MeshCollider mesh && !mesh.convex ? collider.bounds.ClosestPoint(point) : collider.ClosestPoint(point);
                if(collider.enabled && !collider.isTrigger && Vector3.Distance(closest,point)<=approachDistance)
                { TryPlay(); return; }
            }
        }
    }
    public bool TryPlay()
    {
        if(HasPlayed || !entrance.questJumpPrompt || entrance.parrotVoice.isPlaying) return false;
        HasPlayed=true; PlayCount++;
        entrance.parrotVoice.clip=entrance.questJumpPrompt;
        entrance.parrotVoice.loop=false;
        entrance.parrotVoice.Play();
        return true;
    }
}
