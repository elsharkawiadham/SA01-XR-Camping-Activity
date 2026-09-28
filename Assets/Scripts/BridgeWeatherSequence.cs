using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>One storm per visit: cross the far end, wait 3 seconds, rain for 20 seconds, then clear.</summary>
public class BridgeWeatherSequence : MonoBehaviour
{
    public enum Stage { WaitingForCrossing, Delay, Raining, Clearing, Complete }
    public BridgeEntranceSequence entrance;
    public Transform farBridgeEdge;
    public float crossingWidth = 3;
    public float stormDelay = 3;
    public float rainDuration = 20;
    public float cloudTransition = 5;
    public float clearingDuration = 8;
    public Transform cloudField;
    public ParticleSystem rain;
    public AudioSource rainAudio, flyingVoice;
    public Transform flyingParrot, leftWing, rightWing;
    public Text warningSubtitle;
    public ParticleSystem[] bonfireParticles;
    public Light[] bonfireLights;
    public AudioSource[] bonfireAudio;
    public Animator[] bonfireAnimators;
    public string warning = "Oh no! It's about to rain. Don't worry, it usually takes a few seconds.";
    public Stage CurrentStage { get; private set; }
    public float RainTimeRemaining { get; private set; }
    public bool FireExtinguished { get; private set; }
    public float WeatherStrength { get; private set; }
    public int StormPlayCount { get; private set; }
    float originalAmbientIntensity;
    Color originalAmbient, originalFogColor;
    bool originalFog;
    float originalFogDensity;
    Material clearSky, wetSky;
    Vector3 cloudHome;
    Vector3 birdHome;
    Quaternion leftRest, rightRest;
    bool birdVisible;
    bool armed;
    float lastSide;
    float greetingVolume;
    bool weatherStarted;

    void Awake()
    {
        flyingVoice.playOnAwake=false;
        flyingVoice.loop=false;
        flyingVoice.Stop();
        cloudHome = cloudField.position;
        ParrotGuidePresentation.FrameBird(flyingParrot,entrance.player.Camera.transform);
        birdHome = flyingParrot.localPosition;
        leftRest = leftWing.localRotation; rightRest = rightWing.localRotation;
        cloudField.gameObject.SetActive(false);
        rain.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        rainAudio.volume=0;
        flyingParrot.gameObject.SetActive(false);
        warningSubtitle.transform.parent.gameObject.SetActive(false);
        greetingVolume=entrance.parrotVoice.volume;
    }
    void Start()
    {
        lastSide=Side(entrance.player.Camera.transform.position);
        armed=lastSide<0;
    }
    float Side(Vector3 point) => Vector3.Dot(point-farBridgeEdge.position,farBridgeEdge.forward);
    void Update()
    {
        var camera=entrance.player.Camera.transform;
        if(CurrentStage==Stage.WaitingForCrossing)
        {
            float side=Side(camera.position);
            if(side<0) armed=true;
            float lateral=Mathf.Abs(Vector3.Dot(camera.position-farBridgeEdge.position,farBridgeEdge.right));
            // The arrival marker lies just beyond this plane, so walking and teleport both work.
            if(armed && lastSide<0 && side>=0 && lateral<=crossingWidth)
                StartCoroutine(Storm());
            lastSide=side;
        }
        rain.transform.position=camera.position+Vector3.up*8;
        if(birdVisible)
        {
            leftWing.localRotation=leftRest*Quaternion.Euler(0,0,Mathf.Sin(Time.time*17)*32);
            rightWing.localRotation=rightRest*Quaternion.Euler(0,0,-Mathf.Sin(Time.time*17)*32);
            entrance.parrotVoice.volume=0;
        }
        else entrance.parrotVoice.volume=greetingVolume;
    }
    IEnumerator Storm()
    {
        if(StormPlayCount>0) yield break;
        StormPlayCount++;
        CurrentStage=Stage.Delay;
        yield return new WaitForSeconds(stormDelay);
        BeginWeather();
        CurrentStage=Stage.Raining;
        StartCoroutine(ParrotWarning());
        rain.Play(); rainAudio.Play();
        ExtinguishFire();
        // The twenty seconds begin when the first rain starts, including the cloud transition.
        float elapsed=0;
        while(elapsed<rainDuration)
        {
            RainTimeRemaining=Mathf.Max(0,rainDuration-elapsed);
            ApplyWeather(Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/Mathf.Max(0.1f,cloudTransition))));
            elapsed+=Time.deltaTime;
            yield return null;
        }
        RainTimeRemaining=0;
        rain.Stop(true,ParticleSystemStopBehavior.StopEmitting);
        rainAudio.Stop();
        CurrentStage=Stage.Clearing;
        for(float t=0;t<clearingDuration;t+=Time.deltaTime)
        {
            float fraction=Mathf.SmoothStep(0,1,t/clearingDuration);
            ApplyWeather(1-fraction);
            cloudField.position=cloudHome+Vector3.right*fraction*150;
            yield return null;
        }
        ApplyWeather(0);
        rainAudio.Stop(); cloudField.gameObject.SetActive(false);
        RestoreSky();
        CurrentStage=Stage.Complete;
    }
    void BeginWeather()
    {
        weatherStarted=true;
        entrance.WeatherControlsLighting=true;
        clearSky=RenderSettings.skybox;
        if(clearSky) { wetSky=new Material(clearSky); RenderSettings.skybox=wetSky; }
        originalAmbientIntensity=Mathf.Max(0.8f,RenderSettings.ambientIntensity);
        originalAmbient=RenderSettings.ambientLight;
        originalFog=RenderSettings.fog; originalFogColor=RenderSettings.fogColor; originalFogDensity=RenderSettings.fogDensity;
        cloudField.gameObject.SetActive(true);
    }
    void ApplyWeather(float strength)
    {
        WeatherStrength=strength;
        if(entrance.sunriseLight)
        {
            entrance.sunriseLight.intensity=Mathf.Lerp(entrance.daylightIntensity,0.12f,strength);
            entrance.sunriseLight.color=Color.Lerp(new Color(1,0.95f,0.84f),new Color(0.65f,0.7f,0.76f),strength);
            entrance.sunriseLight.transform.rotation=Quaternion.Euler(32,entrance.sunriseLight.transform.eulerAngles.y,0);
        }
        RenderSettings.ambientIntensity=Mathf.Lerp(originalAmbientIntensity,0.35f,strength);
        RenderSettings.ambientLight=Color.Lerp(originalAmbient,new Color(0.24f,0.27f,0.3f),strength);
        RenderSettings.fog=strength>0.01f || originalFog;
        RenderSettings.fogColor=Color.Lerp(originalFogColor,new Color(0.38f,0.42f,0.46f),strength);
        RenderSettings.fogDensity=Mathf.Lerp(originalFogDensity,0.018f,strength);
        if(wetSky)
        {
            if(wetSky.HasProperty("_Exposure")) wetSky.SetFloat("_Exposure",Mathf.Lerp(1,0.38f,strength));
            if(wetSky.HasProperty("_SkyTint")) wetSky.SetColor("_SkyTint",Color.Lerp(clearSky.GetColor("_SkyTint"),new Color(0.45f,0.45f,0.45f),strength));
        }
        if(CurrentStage!=Stage.Clearing) cloudField.position=cloudHome+Vector3.left*(1-strength)*150;
        rainAudio.volume=strength*(flyingVoice.isPlaying?0.12f:0.3f);
    }
    public void ExtinguishFire()
    {
        foreach(var animator in bonfireAnimators) if(animator) animator.enabled=false;
        foreach(var particles in bonfireParticles) if(particles) particles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        foreach(var light in bonfireLights) if(light) light.enabled=false;
        foreach(var source in bonfireAudio) if(source) source.Stop();
        FireExtinguished=true;
    }
    IEnumerator ParrotWarning()
    {
        birdVisible=true;
        flyingParrot.gameObject.SetActive(true);
        warningSubtitle.text=warning;
        warningSubtitle.transform.parent.gameObject.SetActive(true);
        var offscreen=birdHome+Vector3.left*2+Vector3.up;
        for(float t=0;t<0.8f;t+=Time.deltaTime)
        { flyingParrot.localPosition=Vector3.Lerp(offscreen,birdHome,Mathf.SmoothStep(0,1,t/0.8f)); yield return null; }
        flyingParrot.localPosition=birdHome;
        flyingVoice.Play();
        yield return new WaitForSeconds(flyingVoice.clip ? flyingVoice.clip.length/flyingVoice.pitch+0.8f : 6);
        for(float t=0;t<1;t+=Time.deltaTime)
        { flyingParrot.localPosition=Vector3.Lerp(birdHome,offscreen,t); yield return null; }
        birdVisible=false; flyingParrot.gameObject.SetActive(false); warningSubtitle.transform.parent.gameObject.SetActive(false);
    }
    void RestoreSky()
    {
        if(!weatherStarted) return;
        if(clearSky && clearSky.HasProperty("_Exposure")) clearSky.SetFloat("_Exposure",1);
        if(wetSky) { if(RenderSettings.skybox==wetSky) RenderSettings.skybox=clearSky; Destroy(wetSky); wetSky=null; }
        RenderSettings.fog=originalFog; RenderSettings.fogColor=originalFogColor; RenderSettings.fogDensity=originalFogDensity;
    }
    void OnDestroy() { RestoreSky(); }
}

