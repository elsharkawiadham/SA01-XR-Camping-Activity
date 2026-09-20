using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;

/// <summary>The entrance choice is available to both tracked XR rays and a desktop mouse.</summary>
public class BridgeEntranceSequence : MonoBehaviour
{
    public XROrigin player;
    public Transform arrival;
    public AudioSource parrotVoice;
    public AudioSource[] ambience;
    public Text subtitle;
    public Text status;
    public Button walkButton, teleportButton;
    public Image fade;
    public Transform parrotHead, parrotBeak;
    public Transform bridgeApproach;
    public AudioClip desktopJumpPrompt, questJumpPrompt;
    public float approachPromptRadius = 3.5f;
    public bool WelcomePlayed { get; private set; }
    public int WelcomePlayCount { get; private set; }
    [Header("Sunrise opening")]
    public float sunriseDuration = 12f;
    public float daylightIntensity = 1.2f;
    public Light sunriseLight;
    public bool WeatherControlsLighting { get; set; }
    float dawnProgress;
    Material originalSky, sunriseSky;
    public const string Greeting = "Welcome to this public space! Explore, and enjoy your stay in this magical campsite.";
    public bool HasChosen { get; private set; }
    public bool Transitioning { get; private set; }
    readonly List<float> ambienceVolumes = new List<float>();
    NatureDesktopPreview desktop;
    Quaternion headRest, beakRest;

    void Awake()
    {
        parrotVoice.playOnAwake=false;
        parrotVoice.loop=false;
        parrotVoice.Stop();
        desktop = player.GetComponent<NatureDesktopPreview>();
        if (desktop) desktop.MovementAllowed = true;
        foreach (var source in ambience) { ambienceVolumes.Add(source.volume); source.volume = 0; }
        fade.color = Color.black;
        headRest = parrotHead.localRotation;
        beakRest = parrotBeak.localRotation;
        walkButton.onClick.AddListener(ChooseWalk);
        teleportButton.onClick.AddListener(ChooseTeleport);
    }

    IEnumerator Start()
    {
        status.text = "Explore freely — walk across, or teleport if you prefer.";
        subtitle.text = "Your feathered guide";
        StartCoroutine(Sunrise());
        yield return new WaitForSeconds(2.5f);
        if (WelcomePlayed) yield break;
        WelcomePlayed = true;
        WelcomePlayCount++;
        subtitle.text = Greeting;
        parrotVoice.loop = false;
        parrotVoice.Play();
    }

    void Update()
    {
        bool talking = parrotVoice.isPlaying;
        parrotHead.localRotation = headRest * Quaternion.Euler(0, Mathf.Sin(Time.time * 1.2f) * 7, Mathf.Sin(Time.time * 1.8f) * 3);
        parrotBeak.localRotation = beakRest * Quaternion.Euler(talking ? (Mathf.Sin(Time.time * 22) + 1) * 10 : 0, 0, 0);
        for (int i = 0; i < ambience.Length; i++)
            ambience[i].volume = Mathf.Lerp(ambience[i].volume, ambienceVolumes[i] * dawnProgress * (talking ? 0.35f : 1), Time.deltaTime * 3);
    }

    public void ChooseWalk()
    {
        if (Transitioning) return;
        status.text = "Follow the wooden bridge. Enjoy the view!";
        UnlockMovement();
    }

    public void ChooseTeleport()
    {
        if (HasChosen || Transitioning) return;
        StartCoroutine(CrossBridge());
    }

    IEnumerator CrossBridge()
    {
        Transitioning = true;
        SetButtons(false);
        yield return FadeTo(1);
        var body = player.GetComponent<CharacterController>();
        bool bodyEnabled = body && body.enabled;
        if (body) body.enabled = false;
        // Place the visitor's actual tracked head above the landing, including room-scale offsets.
        player.MatchOriginUpCameraForward(Vector3.up, arrival.forward);
        float height = player.CameraInOriginSpaceHeight;
        player.MoveCameraToWorldLocation(arrival.position + Vector3.up * height);
        if (body) body.enabled = bodyEnabled;
        Physics.SyncTransforms();
        yield return new WaitForSeconds(0.12f);
        yield return FadeTo(0);
        HasChosen = true;
        Transitioning = false;
        status.text = "Welcome to the campsite. Your exploration begins here.";
        UnlockMovement();
    }

    IEnumerator FadeTo(float target)
    {
        float start = fade.color.a;
        for (float elapsed = 0; elapsed < 0.25f; elapsed += Time.unscaledDeltaTime)
        {
            fade.color = new Color(0, 0, 0, Mathf.Lerp(start, target, elapsed / 0.25f));
            yield return null;
        }
        fade.color = new Color(0, 0, 0, target);
    }

    void UnlockMovement()
    {
        if (desktop) desktop.MovementAllowed = true;
    }
    IEnumerator Sunrise()
    {
        if (!sunriseLight)
            foreach (var light in FindObjectsByType<Light>())
                if (light.type == LightType.Directional && light.enabled) { sunriseLight = light; break; }
        float endIntensity = Mathf.Max(0.1f, daylightIntensity);
        if (sunriseLight) sunriseLight.lightmapBakeType = LightmapBakeType.Realtime;
        Color endColor = new Color(1f, 0.95f, 0.84f);
        Quaternion endRotation = sunriseLight ? Quaternion.Euler(32, sunriseLight.transform.eulerAngles.y, 0) : Quaternion.identity;
        Quaternion startRotation = sunriseLight ? Quaternion.Euler(3, sunriseLight.transform.eulerAngles.y, 0) : endRotation;
        Color endAmbient = RenderSettings.ambientLight;
        float endAmbientIntensity = Mathf.Max(0.8f, RenderSettings.ambientIntensity);
        originalSky = RenderSettings.skybox;
        float endExposure = 1;
        if (originalSky)
        {
            sunriseSky = new Material(originalSky);
            RenderSettings.skybox = sunriseSky;
            if (sunriseSky.HasProperty("_Exposure")) endExposure = sunriseSky.GetFloat("_Exposure");
        }
        bool openingFadeFinished = false;
        float duration = Mathf.Max(2, sunriseDuration);
        for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
        {
            if (WeatherControlsLighting) { dawnProgress = 1; yield break; }
            dawnProgress = Mathf.SmoothStep(0, 1, elapsed / duration);
            if (sunriseLight)
            {
                sunriseLight.intensity = Mathf.Lerp(0.005f, endIntensity, dawnProgress);
                sunriseLight.color = Color.Lerp(new Color(1, 0.38f, 0.12f), endColor, dawnProgress);
                sunriseLight.transform.rotation = Quaternion.Slerp(startRotation, endRotation, dawnProgress);
            }
            RenderSettings.ambientLight = Color.Lerp(new Color(0.005f,0.009f,0.02f), endAmbient, dawnProgress);
            RenderSettings.ambientIntensity = Mathf.Lerp(0.015f,endAmbientIntensity,dawnProgress);
            if (sunriseSky && sunriseSky.HasProperty("_Exposure")) sunriseSky.SetFloat("_Exposure",Mathf.Lerp(0.015f,endExposure,dawnProgress));
            // A teleport owns the comfort fade once requested; never fight it with the opening.
            if (Transitioning) openingFadeFinished = true;
            if (!openingFadeFinished)
            {
                fade.color = new Color(0,0,0,1-Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/2)));
                if (elapsed >= 2) openingFadeFinished = true;
            }
            yield return null;
        }
        dawnProgress = 1;
        if (sunriseLight) { sunriseLight.intensity=endIntensity; sunriseLight.color=endColor; sunriseLight.transform.rotation=endRotation; }
        RenderSettings.ambientLight=endAmbient; RenderSettings.ambientIntensity=endAmbientIntensity;
        if (sunriseSky && sunriseSky.HasProperty("_Exposure")) sunriseSky.SetFloat("_Exposure",endExposure);
    }
    void OnDestroy()
    {
        if (sunriseSky) { if (RenderSettings.skybox == sunriseSky) RenderSettings.skybox=originalSky; Destroy(sunriseSky); }
    }
    void SetButtons(bool active) { walkButton.interactable = active; teleportButton.interactable = active; }
}
