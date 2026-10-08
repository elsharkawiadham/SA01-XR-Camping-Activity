using UnityEngine;
using UnityEngine.UI;

/// <summary>Shared readable captions and the camera-relative welcome fly-in.</summary>
public class ParrotGuidePresentation : MonoBehaviour
{
    public BridgeEntranceSequence entrance;
    public BridgeWeatherSequence weather;
    public CanvasGroup card;
    public Text caption, speaker;
    public AudioClip firewoodPrompt;
    public AudioClip woodCollectedPrompt;
    public AudioClip safeNightClip, morningClip;
    public Image progress;
    public Transform welcomeBird,leftWing,rightWing,beak;
    Vector3 home;
    Quaternion leftRest,rightRest,beakRest;
    float visibility, lastSpeech=-100;
    string retained="";
    float backpackHintUntil;
    float nightWarningUntil;
    float tentHintUntil;
    float safeNightUntil, morningGreetingUntil;
    public void ShowTentHint(AudioClip clip)
    {
        tentHintUntil=Time.time+(clip?clip.length:10)+1;
        if(clip) { entrance.parrotVoice.clip=clip; entrance.parrotVoice.loop=false; entrance.parrotVoice.Play(); }
    }
    public AudioClip nightWarningClip;
    public const string NightWarning="Now comes the funny part: it's night! Try to keep the fire running to avoid any dangerous animals getting closer.";
    public void ShowNightWarning(AudioClip clip)
    {
        nightWarningClip=clip;
        nightWarningUntil=Time.time+(clip?clip.length:14f)+2;
        if(clip) { entrance.parrotVoice.clip=clip; entrance.parrotVoice.loop=false; entrance.parrotVoice.Play(); }
    }
    public void ShowSafeNightPrompt(AudioClip clip)
    {
        safeNightUntil=Time.time+(clip?clip.length+1f:10f);
        nightWarningUntil=0; tentHintUntil=0;
        if(clip) { entrance.parrotVoice.clip=clip; entrance.parrotVoice.loop=false; entrance.parrotVoice.Play(); }
    }
    public void ShowMorningGreeting(AudioClip clip)
    {
        morningGreetingUntil=Time.time+(clip?clip.length+2f:10f);
        safeNightUntil=0; nightWarningUntil=0; tentHintUntil=0;
        if(clip) { entrance.parrotVoice.clip=clip; entrance.parrotVoice.loop=false; entrance.parrotVoice.Play(); }
    }
    public void ShowBackpackHint() { backpackHintUntil=Time.time+10f; }
    public void HideBackpackHint() { backpackHintUntil=0; }
    void Awake()
    {
        FrameBird(welcomeBird,entrance.player.Camera.transform);
        if(entrance.parrotVoice && entrance.parrotVoice.transform!=entrance.player.Camera.transform) entrance.parrotVoice.transform.position=entrance.player.Camera.transform.TransformPoint(GuideViewPosition);
        home=welcomeBird.localPosition; leftRest=leftWing.localRotation; rightRest=rightWing.localRotation;
        if(beak) beakRest=beak.localRotation;
        welcomeBird.gameObject.SetActive(false); card.alpha=0; card.blocksRaycasts=false;
    }
    // Use the visible model's center, since the imported bird pivot is off-center.
    public static readonly Vector3 GuideViewPosition=new Vector3(.12f,.10f,2.8f);
    public static void FrameBird(Transform bird,Transform camera)
    {
        var renderers=bird.GetComponentsInChildren<Renderer>(true);
        if(renderers.Length==0) return;
        Bounds bounds=new Bounds(); bool first=true;
        foreach(var renderer in renderers)
        {
            var local=renderer.localBounds;
            for(int x=-1;x<=1;x+=2) for(int y=-1;y<=1;y+=2) for(int z=-1;z<=1;z+=2)
            {
                var point=renderer.transform.TransformPoint(local.center+Vector3.Scale(local.extents,new Vector3(x,y,z)));
                if(first) {bounds=new Bounds(point,Vector3.zero);first=false;} else bounds.Encapsulate(point);
            }
        }
        bird.position+=camera.TransformPoint(GuideViewPosition)-bounds.center;
    }
    void LateUpdate()
    {
        bool storm=weather && weather.flyingParrot.gameObject.activeSelf;
        var source=storm?weather.flyingVoice:entrance.parrotVoice;
        bool speaking=source && source.isPlaying;
        if(speaking)
        {
            float fraction=source.clip ? Mathf.Clamp01(source.time/source.clip.length) : 0;
            string[] phrases=storm ? new[]{"Oh no! It's about to rain.","Don't worry, it usually takes a few seconds."}
                : woodCollectedPrompt && source.clip==woodCollectedPrompt ? new[]{"Bring them to the bonfire","and try to fire them."}
                : firewoodPrompt && source.clip==firewoodPrompt ? new[]{"Don't worry about the fire.","Collect some wood and fire it back."}
                : source.clip==entrance.questJumpPrompt ? new[]{"Press A on your right controller to jump.","You can jump over this log."}
                : new[]{"Welcome to this public space!","Explore, and enjoy your stay in this magical campsite."};
            float split=storm?0.4f:source.clip==entrance.questJumpPrompt?0.72f:0.38f;
            retained=phrases[fraction<split?0:1];
            lastSpeech=Time.time; progress.fillAmount=fraction;
        }
        bool backpackHint=Time.time<backpackHintUntil && !storm && !speaking;
        bool visible=backpackHint || speaking || Time.time-lastSpeech<1.8f;
        card.gameObject.SetActive(visible);
        card.alpha=Mathf.MoveTowards(card.alpha,visible?1:0,Time.deltaTime*4);
        caption.text=retained;
        if(backpackHint)
        {
            caption.text="Open your backpack on the ground and take the lighter.\nHold grip to carry it; release grip to put it down.";
            progress.fillAmount=1;
        }
        speaker.text=storm?"YOUR GUIDE  /  A PASSING SHOWER":woodCollectedPrompt && source.clip==woodCollectedPrompt?"SCENE 03  /  WOOD COLLECTED":firewoodPrompt && source.clip==firewoodPrompt?"SCENE 03  /  RESTORING THE CAMPFIRE":source.clip==entrance.questJumpPrompt?"YOUR GUIDE  /  JUMPING OVER LOGS":"YOUR GUIDE  /  WELCOME TO THE CAMPSITE";
        if(backpackHint) speaker.text="YOUR GUIDE  /  FIND THE LIGHTER";
        bool nightWarning=!storm && Time.time<nightWarningUntil;
        bool tentHint=!storm && Time.time<tentHintUntil;
        if(tentHint)
        {
            caption.text="Press B on your right controller to crouch.\nEnter the tent; press B again outside to stand.";
            speaker.text="YOUR GUIDE  /  ENTERING THE TENT"; card.gameObject.SetActive(true); card.alpha=1;
        }
        if(nightWarning)
        {
            float fraction=nightWarningClip && entrance.parrotVoice.isPlaying ? entrance.parrotVoice.time/nightWarningClip.length : 1;
            caption.text=fraction<.3f ? "Now comes the funny part: it's night!" : fraction<.65f ? "Try to keep the fire running" : "to avoid any dangerous animals getting closer.";
            speaker.text="YOUR GUIDE  /  NIGHTFALL";
            card.gameObject.SetActive(true); card.alpha=1; progress.fillAmount=1;
        }
        bool safeNight=!storm && Time.time<safeNightUntil;
        if(safeNight)
        {
            caption.text="Good job! You are ready to sleep safely in the tent.";
            speaker.text="YOUR GUIDE  /  CAMP SECURE";
            card.gameObject.SetActive(true); card.alpha=1; progress.fillAmount=1;
        }
        bool morningGreeting=!storm && Time.time<morningGreetingUntil;
        if(morningGreeting)
        {
            caption.text="Good morning, sunshine! What do you want to do today?";
            speaker.text="YOUR GUIDE  /  A NEW DAY";
            card.gameObject.SetActive(true); card.alpha=1; progress.fillAmount=1;
        }
        bool showBird=!storm && (tentHint || nightWarning || safeNight || morningGreeting || backpackHint || speaking || Time.time-lastSpeech<1.2f);
        visibility=Mathf.MoveTowards(visibility,showBird?1:0,Time.deltaTime*1.3f);
        welcomeBird.gameObject.SetActive(visibility>0);
        welcomeBird.localPosition=home+Vector3.right*(1-Mathf.SmoothStep(0,1,visibility))*2.5f+Vector3.up*Mathf.Sin(Time.time*2)*0.015f;
        float flap=Mathf.Sin(Time.time*16)*30;
        leftWing.localRotation=leftRest*Quaternion.Euler(0,0,flap);
        rightWing.localRotation=rightRest*Quaternion.Euler(0,0,-flap);
        if(beak) beak.localRotation=beakRest*Quaternion.Euler(speaking?(Mathf.Sin(Time.time*22)+1)*10:0,0,0);
    }
}
