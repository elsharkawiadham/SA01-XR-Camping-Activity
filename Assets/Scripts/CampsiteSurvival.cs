using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Continues the existing campfire quest; all times are gameplay seconds.
[DefaultExecutionOrder(300)]
public class CampsiteSurvival : MonoBehaviour
{
    public CampfireWoodQuest quest;
    public GameObject closedTent,openTent;
    public CampfireQuestItem axe;
    public Transform axeHead;
    public Collider choppingBlock;
    public Transform woodSpawn;
    public GameObject fuelPrefab;
    public Light[] lanterns;
    public AudioClip nightSpeech;
    public AudioClip tentSpeech,cutSound;
    public AudioClip sleepAudio;
    public int TentHintCount {get;private set;}
    bool tentHintPending,axeTriggerBefore,axeHeldBefore;
    AudioSource chopAudio;
    [Range(0f,1f)] public float nightAmbientRetention=0.2f;
    public float secondsUntilSunset=60, secondsAfterNightAnnouncement=30, sunsetDuration=30;
    public float sunriseDuration=8;
    public float maximumFuel=480, initialFuel=480, fuelPerLog=60;
    public int cutsPerLog=3, maxLooseWood=8;
    public bool TentOpen {get;private set;}
    public bool NightStarted {get;private set;}
    public bool NightSafe {get;private set;}
    public bool FireLit {get;private set;}
    public float Fuel {get;private set;}
    public bool CanRelight=>everLit && !FireLit && Fuel>0;
    public string AxeInstruction=>$"AXE • {cuts}/{cutsPerLog} CUTS\nSwing at the stump, or press your axe hand's trigger nearby";
    public string FireStatus=>FireLit
        ? $"FIRE FUEL  •  {Mathf.CeilToInt(100*Fuel/maximumFuel)}%"
        : $"FIRE OUT  •  {Mathf.CeilToInt(100*Fuel/maximumFuel)}%  •  RELIGHT WITH LIGHTER";
    public string Instruction=>!FireLit ? "Add chopped wood, then use the lighter to relight" : NightStarted ? "Chop wood and drop it near the fire to refuel\nSelect a lantern for light • Select the tent to shelter" : "Fire restored • Prepare wood before nightfall\nGrip the axe; chop at the stump • Select the tent to open";
    readonly List<GameObject> looseWood=new List<GameObject>();
    readonly Dictionary<Renderer,Color[]> lanternEmission=new Dictionary<Renderer,Color[]>();
    readonly List<Material> tentMaterials=new List<Material>();
    bool everLit,nightPromptPlayed,sunriseStarted,dayComplete;
    float litAt, nightAnnouncedAt, sunsetAt, sunriseAt, lastCut=-10,lastTentToggle=-10;
    int cuts;
    bool headInside;
    Vector3 lastHead;
    Light[] lights;
    float[] lightIntensity;
    Color[] lightColors;
    bool[] lightWasEnabled;
    float[] fireIntensity,emission,fireVolume;
    Vector3[] flameScale;
    Color ambient, fog;
    AmbientMode ambientMode;
    SphericalHarmonicsL2 ambientProbe;
    Material sky;
    float exposure,reflection;
    ParrotGuidePresentation guide;

    void Awake()
    {
        quest.survival=this;
        quest.PrepareBody(axe.transform);
        chopAudio=choppingBlock.gameObject.AddComponent<AudioSource>(); chopAudio.playOnAwake=false; chopAudio.spatialBlend=1; chopAudio.volume=.5f;
        foreach(var pickup in new[]{axe,quest.tool.GetComponent<CampfireQuestItem>()})
            pickup.gameObject.AddComponent<CampsitePickupRecovery>().Initialize(quest,pickup.transform.position);
        lastHead=axeHead.position;
        openTent.SetActive(false); closedTent.SetActive(true);
        // Imported scenery is one-sided; keep the fabric visible while sheltering inside.
        foreach(var tent in new[]{closedTent,openTent})
            foreach(var renderer in tent.GetComponentsInChildren<Renderer>(true))
            {
                var materials=renderer.materials;
                foreach(var material in materials)
                {
                    if(material.HasProperty("_Cull")) material.SetFloat("_Cull",0);
                    tentMaterials.Add(material);
                }
            }
        foreach(var l in lanterns) l.enabled=false;
        foreach(var l in lanterns)
        {
            foreach(var r in l.GetComponentInParent<CampfireQuestItem>().GetComponentsInChildren<Renderer>())
            {
                var colors=new Color[r.sharedMaterials.Length];
                for(int i=0;i<colors.Length;i++) colors[i]=r.sharedMaterials[i].HasProperty("_EmissionColor")?r.sharedMaterials[i].GetColor("_EmissionColor"):Color.black;
                lanternEmission[r]=colors;
            }
            SetLanternEmission(l);
        }
        var w=quest.intro.weather;
        fireIntensity=new float[w.bonfireLights.Length];
        for(int i=0;i<fireIntensity.Length;i++) fireIntensity[i]=w.bonfireLights[i].intensity;
        emission=new float[w.bonfireParticles.Length]; flameScale=new Vector3[emission.Length];
        for(int i=0;i<emission.Length;i++) { emission[i]=w.bonfireParticles[i].emission.rateOverTimeMultiplier; flameScale[i]=w.bonfireParticles[i].transform.localScale; }
        fireVolume=new float[w.bonfireAudio.Length];
        for(int i=0;i<fireVolume.Length;i++) fireVolume[i]=w.bonfireAudio[i].volume;
        guide=FindAnyObjectByType<ParrotGuidePresentation>();
        CampsiteWorldController.Attach(this);
    }
    public bool Interact(CampfireQuestItem item)
    {
        if(item.kind==CampfireQuestItem.Kind.Tent)
        {
            if(Time.time-lastTentToggle<.4f) return true;
            lastTentToggle=Time.time;
            TentOpen=!TentOpen; closedTent.SetActive(!TentOpen); openTent.SetActive(TentOpen);
            if(TentOpen && TentHintCount==0) tentHintPending=true;
            return true;
        }
        if(item.kind==CampfireQuestItem.Kind.Lantern)
        {
            var light=item.GetComponentInChildren<Light>(true);
            if(light) { light.enabled=!light.enabled; SetLanternEmission(light); }
            return true;
        }
        if(item.kind==CampfireQuestItem.Kind.ChopTarget) return TryCut();
        return false;
    }
    void SetLanternEmission(Light light)
    {
        foreach(var r in light.GetComponentInParent<CampfireQuestItem>().GetComponentsInChildren<Renderer>())
            if(lanternEmission.TryGetValue(r,out var colors))
                for(int i=0;i<colors.Length;i++)
                {
                    var block=new MaterialPropertyBlock(); r.GetPropertyBlock(block,i);
                    block.SetColor("_EmissionColor",light.enabled?colors[i]:Color.black); r.SetPropertyBlock(block,i);
                }
    }
    public void OnIgnited()
    {
        foreach(var animator in quest.intro.weather.bonfireAnimators) if(animator) animator.enabled=false;
        if(!everLit) { everLit=true; Fuel=initialFuel; litAt=Time.time; }
        FireLit=Fuel>0;
        UpdateFire();
    }
    public void OnWolfRetreated()
    {
        if(NightSafe) return;
        NightSafe=true;
        if(guide) guide.ShowSafeNightPrompt(guide.safeNightClip);
    }
    public void BeginSunrise()
    {
        if(!NightStarted || !NightSafe || sunriseStarted) return;
        sunriseStarted=true;
        sunriseAt=Time.time;
    }
    public bool AddFuel()
    {
        if(!everLit || Fuel>=maximumFuel) return false;
        Fuel=Mathf.Min(maximumFuel,Fuel+fuelPerLog);
        UpdateFire(); return true;
    }
    void Update()
    {
        if(tentHintPending && !quest.intro.entrance.parrotVoice.isPlaying && !quest.intro.weather.flyingParrot.gameObject.activeSelf && guide)
        { guide.ShowTentHint(tentSpeech); tentHintPending=false; TentHintCount++; }
        if(everLit && !NightStarted && !dayComplete)
        {
            if(!nightPromptPlayed && Time.time-litAt>=secondsUntilSunset)
            {
                if(guide) guide.ShowNightWarning(nightSpeech);
                nightPromptPlayed=true;
                nightAnnouncedAt=Time.time;
            }
            // Let the full twilight fade finish one minute after the parrot starts its warning.
            float waitBeforeFade=Mathf.Max(0,secondsAfterNightAnnouncement-sunsetDuration);
            if(nightPromptPlayed && Time.time-nightAnnouncedAt>=waitBeforeFade) BeginSunset();
        }
        if(NightStarted && !sunriseStarted)
        {
            UpdateSunset(Mathf.Clamp01((Time.time-sunsetAt)/sunsetDuration));
        }
        else if(NightStarted && sunriseStarted)
        {
            UpdateSunrise(Mathf.Clamp01((Time.time-sunriseAt)/Mathf.Max(.1f,sunriseDuration)));
        }
        // Fuel is measured in seconds and burns whenever the campfire is lit,
        // including daytime, so refueling always has a visible effect.
        if(FireLit) { Fuel=Mathf.Max(0,Fuel-Time.deltaTime*2f); if(Fuel<=0) FireLit=false; UpdateFire(); }
    }
    void LateUpdate()
    {
        bool held=quest.IsHeld(axe);
        bool pressed=held && CampsiteXRInput.Value(axe.transform.IsChildOf(quest.leftHand),"trigger")>.5f;
        if(pressed && !axeTriggerBefore) TryCut();
        axeTriggerBefore=pressed;
        if(!held || !axeHeldBefore) { axeHeldBefore=held; lastHead=axeHead.position; headInside=false; return; }
        // Sweep the blade path so a fast swing cannot skip over the chopping target.
        float distance=Vector3.Distance(choppingBlock.bounds.ClosestPoint(axeHead.position),axeHead.position);
        bool inside=distance<.18f;
        var delta=axeHead.position-lastHead;
        float speed=Time.deltaTime>0 ? delta.magnitude/Time.deltaTime : 0;
        var target=choppingBlock.bounds; target.Expand(.25f);
        bool crossed=delta.sqrMagnitude>.00001f && target.IntersectRay(new Ray(lastHead,delta.normalized),out float entry) && entry<=delta.magnitude;
        if(!headInside && (inside || crossed) && speed>=.3f && delta.magnitude<1.5f) TryCut(crossed);
        if(distance>.28f) headInside=false; else if(inside) headInside=true;
        lastHead=axeHead.position;
    }
    public bool TryCut()=>TryCut(false);
    bool TryCut(bool sweptHit)
    {
        if(!quest.IsHeld(axe) || Time.time-lastCut<.45f || (!sweptHit && Vector3.Distance(choppingBlock.bounds.ClosestPoint(axeHead.position),axeHead.position)>.65f)) return false;
        looseWood.RemoveAll(go=>!go || go.transform.IsChildOf(quest.fire));
        if(looseWood.Count>=maxLooseWood) return false;
        lastCut=Time.time;
        if(cutSound) chopAudio.PlayOneShot(cutSound);
        if(++cuts<cutsPerLog) return true;
        cuts=0;
        var piece=Instantiate(fuelPrefab,woodSpawn.position+Vector3.up*(looseWood.Count*.10f),woodSpawn.rotation);
        var item=piece.GetComponent<CampfireQuestItem>(); item.quest=quest; item.kind=CampfireQuestItem.Kind.FuelWood; item.index=-1;
        piece.SetActive(true); quest.PrepareBody(piece.transform);
        piece.AddComponent<CampsitePickupRecovery>().Initialize(quest,woodSpawn.position);
        var body=piece.GetComponent<Rigidbody>(); body.isKinematic=false; body.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;
        looseWood.Add(piece);
        return true;
    }
    public void BeginSunset()
    {
        if(NightStarted || !everLit) return;
        NightStarted=true; sunsetAt=Time.time; sunriseStarted=false;
        quest.intro.entrance.WeatherControlsLighting=true;
        lights=FindObjectsByType<Light>(); lightIntensity=new float[lights.Length]; lightColors=new Color[lights.Length]; lightWasEnabled=new bool[lights.Length];
        for(int i=0;i<lights.Length;i++) { lightIntensity[i]=lights[i].intensity; lightColors[i]=lights[i].color; lightWasEnabled[i]=lights[i].enabled; }
        ambient=RenderSettings.ambientLight; ambientMode=RenderSettings.ambientMode;
        ambientProbe=RenderSettings.ambientProbe;
        // Baked daylight/probes must not illuminate the campsite after the sun has set.
        foreach(var renderer in FindObjectsByType<Renderer>())
        {
            renderer.lightmapIndex=-1;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        }
        foreach(var terrain in Terrain.activeTerrains)
        {
            terrain.lightmapIndex=-1;
            terrain.realtimeLightmapIndex=-1;
        }
        LightmapSettings.lightmaps=System.Array.Empty<LightmapData>();
        fog=RenderSettings.fogColor; reflection=RenderSettings.reflectionIntensity;
        RenderSettings.ambientMode=AmbientMode.Flat;
        if(RenderSettings.skybox) { sky=new Material(RenderSettings.skybox); RenderSettings.skybox=sky; if(sky.HasProperty("_Exposure")) exposure=sky.GetFloat("_Exposure"); }
    }
    void UpdateSunset(float t)
    {
        float fade=Mathf.SmoothStep(0,1,t);
        float ambientRetention=Mathf.Lerp(1f,nightAmbientRetention,fade);
        for(int i=0;i<lights.Length;i++)
        {
            var l=lights[i]; if(!l || System.Array.IndexOf(lanterns,l)>=0 || System.Array.IndexOf(quest.intro.weather.bonfireLights,l)>=0) continue;
            l.intensity=lightIntensity[i]*(1-fade);
            if(l.type==LightType.Directional) l.color=Color.Lerp(new Color(1,.95f,.84f),new Color(1,.24f,.06f),fade);
            if(t>=1) l.enabled=false;
        }
        // Keep a small ambient floor so the campsite remains visible after the sun sets.
        RenderSettings.ambientLight=ambient*ambientRetention;
        var probe=ambientProbe;
        for(int channel=0;channel<3;channel++) for(int coefficient=0;coefficient<9;coefficient++) probe[channel,coefficient]*=ambientRetention;
        RenderSettings.ambientProbe=probe;
        RenderSettings.reflectionIntensity=reflection*ambientRetention;
        RenderSettings.fogColor=fog*ambientRetention;
        if(sky && sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure",exposure*ambientRetention);
    }
    void UpdateSunrise(float t)
    {
        float fade=Mathf.SmoothStep(0,1,t);
        float ambientRetention=Mathf.Lerp(nightAmbientRetention,1f,fade);
        for(int i=0;i<lights.Length;i++)
        {
            var light=lights[i];
            if(!light || System.Array.IndexOf(lanterns,light)>=0 || System.Array.IndexOf(quest.intro.weather.bonfireLights,light)>=0) continue;
            light.enabled=lightWasEnabled[i];
            if(lightWasEnabled[i]) light.intensity=lightIntensity[i]*fade;
            if(light.type==LightType.Directional) light.color=Color.Lerp(new Color(1,.24f,.06f),lightColors[i],fade);
        }
        RenderSettings.ambientLight=ambient*ambientRetention;
        var probe=ambientProbe;
        for(int channel=0;channel<3;channel++) for(int coefficient=0;coefficient<9;coefficient++) probe[channel,coefficient]*=ambientRetention;
        RenderSettings.ambientProbe=probe;
        RenderSettings.reflectionIntensity=reflection*ambientRetention;
        RenderSettings.fogColor=Color.Lerp(fog*nightAmbientRetention,fog,fade);
        if(sky && sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure",Mathf.Lerp(exposure*nightAmbientRetention,exposure,fade));
        if(t>=1f)
        {
            for(int i=0;i<lights.Length;i++)
            {
                var light=lights[i]; if(!light) continue;
                if(System.Array.IndexOf(lanterns,light)>=0 || System.Array.IndexOf(quest.intro.weather.bonfireLights,light)>=0) continue;
                light.enabled=lightWasEnabled[i]; light.intensity=lightIntensity[i]; light.color=lightColors[i];
            }
            RenderSettings.ambientMode=ambientMode;
            quest.intro.entrance.WeatherControlsLighting=false;
            NightStarted=false; sunriseStarted=false; dayComplete=true;
        }
    }
    void UpdateFire()
    {
        float strength=FireLit?Mathf.Clamp01(Fuel/initialFuel):0;
        var w=quest.intro.weather;
        for(int i=0;i<w.bonfireLights.Length;i++) { w.bonfireLights[i].enabled=FireLit; w.bonfireLights[i].intensity=fireIntensity[i]*strength; }
        for(int i=0;i<w.bonfireParticles.Length;i++)
        {
            var p=w.bonfireParticles[i]; var e=p.emission; e.rateOverTimeMultiplier=emission[i]*strength;
            p.transform.localScale=flameScale[i]*Mathf.Lerp(.2f,1,strength);
            if(!FireLit) p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear); else if(!p.isPlaying) p.Play();
        }
        for(int i=0;i<w.bonfireAudio.Length;i++) { var a=w.bonfireAudio[i]; a.volume=fireVolume[i]*strength; if(!FireLit) a.Stop(); else if(!a.isPlaying) a.Play(); }
    }
    void OnDestroy() { if(sky) Destroy(sky); foreach(var material in tentMaterials) Destroy(material); }
}
