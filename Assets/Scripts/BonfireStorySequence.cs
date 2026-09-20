using UnityEngine;

/// <summary>Scene 3 begins once near the extinguished campfire after the shower clears.</summary>
public class BonfireStorySequence : MonoBehaviour
{
    public BridgeEntranceSequence entrance;
    public BridgeWeatherSequence weather;
    public Transform campfire;
    public AudioClip firewoodPrompt;
    public float approachDistance=2.5f;
    public bool HasStarted { get; private set; }
    public int PlayCount { get; private set; }
    void Update()
    {
        if(HasStarted || !firewoodPrompt || !weather.FireExtinguished || weather.CurrentStage!=BridgeWeatherSequence.Stage.Complete) return;
        if(entrance.Transitioning || entrance.parrotVoice.isPlaying || weather.flyingParrot.gameObject.activeSelf) return;
        var offset=entrance.player.Camera.transform.position-campfire.position;
        if(Mathf.Abs(offset.y)>3.5f) return;
        offset.y=0;
        if(offset.sqrMagnitude>approachDistance*approachDistance) return;
        HasStarted=true; PlayCount++;
        entrance.parrotVoice.clip=firewoodPrompt;
        entrance.parrotVoice.loop=false;
        entrance.parrotVoice.Play();
    }
}
