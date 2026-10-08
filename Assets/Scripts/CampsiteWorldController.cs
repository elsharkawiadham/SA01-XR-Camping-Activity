using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Rendering;
using UnityEngine.UI;

// Adds the Quest-friendly campsite grass, lighting and low-fuel wolf encounter.
public sealed class CampsiteWorldController : MonoBehaviour
{
    CampsiteSurvival survival;
    CampfireWoodQuest quest;
    Transform playerCamera;
    Transform forestSpawn;
    GameObject wolf;
    readonly List<Transform> legs = new List<Transform>();
    readonly List<UnityEngine.Object> ownedObjects = new List<UnityEngine.Object>();
    AudioClip wolfCall, wolfEating;
    AudioSource wolfAudio;
    AudioSource sleepAudioSource;
    ParrotGuidePresentation guide;
    Vector3 wolfHome;
    bool initialized, wolfApproaching, wolfRetreating, attacking, gameOver, restartArmed;
    bool enteredSafeTent, sleepPromptReady, sleeping, slept, morningGreetingStarted;
    bool sleepButtonLeft, sleepButtonArmed;
    string sleepButtonControl, sleepButtonLabel;
    float sleepStartedAt, previousTimeScale;
    float nextCall;
    GameObject gameOverCanvas, sleepPromptCanvas, sleepFadeCanvas;
    TextMeshProUGUI sleepPromptText;
    CanvasGroup sleepFadeGroup;

    public static CampsiteWorldController Attach(CampsiteSurvival owner)
    {
        var controller = owner.GetComponent<CampsiteWorldController>() ?? owner.gameObject.AddComponent<CampsiteWorldController>();
        controller.Initialize(owner);
        return controller;
    }

    void Initialize(CampsiteSurvival owner)
    {
        if (initialized) return;
        initialized = true;
        survival = owner;
        quest = owner.quest;
        guide = FindAnyObjectByType<ParrotGuidePresentation>();
        playerCamera = quest.intro.entrance.player.Camera.transform;
        MatchOpenTentToClosedTent();
        ConfigureGroundAndTreeShadows();
        CreateMovingGrass();
        CreateWolf();
    }

    void MatchOpenTentToClosedTent()
    {
        if (!survival.closedTent || !survival.openTent) return;
        survival.closedTent.SetActive(true);
        survival.openTent.SetActive(true);
        if (TryGetRendererBounds(survival.closedTent, out var closedBounds) && TryGetRendererBounds(survival.openTent, out var openBounds))
        {
            Vector3 ratio = new Vector3(
                SafeRatio(closedBounds.size.x, openBounds.size.x),
                SafeRatio(closedBounds.size.y, openBounds.size.y),
                SafeRatio(closedBounds.size.z, openBounds.size.z));
            survival.openTent.transform.localScale = Vector3.Scale(survival.openTent.transform.localScale, ratio);
            if (TryGetRendererBounds(survival.openTent, out openBounds))
            {
                Vector3 correction = closedBounds.center - openBounds.center;
                correction.y = closedBounds.min.y - openBounds.min.y;
                survival.openTent.transform.position += correction;
            }
        }
        survival.openTent.SetActive(false);
    }

    static float SafeRatio(float wanted, float actual) => actual > .001f ? wanted / actual : 1f;

    static bool TryGetRendererBounds(GameObject root, out Bounds bounds)
    {
        var renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) { bounds = default; return false; }
        bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
        return bounds.size.sqrMagnitude > .0001f;
    }

    void ConfigureGroundAndTreeShadows()
    {
        QualitySettings.shadowDistance = Mathf.Max(QualitySettings.shadowDistance, 35f);
        var directional = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (var light in directional)
            if (light && light.type == LightType.Directional)
            {
                light.shadows = LightShadows.Soft;
                light.shadowStrength = .78f;
            }

        foreach (var terrain in Terrain.activeTerrains)
        {
            terrain.drawInstanced = true;
            terrain.shadowCastingMode = ShadowCastingMode.TwoSided;
            terrain.reflectionProbeUsage = ReflectionProbeUsage.Off;
            var template = terrain.materialTemplate;
            if (template)
            {
                var matte = new Material(template);
                SetMatteProperties(matte);
                terrain.materialTemplate = matte;
                ownedObjects.Add(matte);
            }
        }

        foreach (var tree in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!tree.name.StartsWith("Tree_", StringComparison.OrdinalIgnoreCase)) continue;
            foreach (var renderer in tree.GetComponentsInChildren<Renderer>(true))
            {
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
        }

        foreach (var renderer in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string label = renderer.name.ToLowerInvariant();
            if (!(label.Contains("ground") || label.Contains("floor") || label.Contains("terrain") || label.Contains("path"))) continue;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            foreach (var material in renderer.materials)
            {
                MakeMaterialMatte(material);
                ownedObjects.Add(material);
            }
        }
    }

    static void MakeMaterialMatte(Material material)
    {
        if (material) SetMatteProperties(material);
    }

    static void SetMatteProperties(Material material)
    {
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0f);
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 0f);
        if (material.HasProperty("_SpecularHighlights")) material.SetFloat("_SpecularHighlights", 0f);
        if (material.HasProperty("_EnvironmentReflections")) material.SetFloat("_EnvironmentReflections", 0f);
    }

    void CreateMovingGrass()
    {
        Terrain terrain = Terrain.activeTerrains.Length > 0 ? Terrain.activeTerrains[0] : null;
        Shader shader = Shader.Find("Campsite/Wind Grass");
        if (!terrain || !shader || !quest.fire) return;

        var vertices = new List<Vector3>(18000);
        var colors = new List<Color>(18000);
        var triangles = new List<int>(27000);
        var random = new System.Random(86421);
        Vector3 center = quest.fire.position;
        int clumps = 1100;
        for (int i = 0; i < clumps; i++)
        {
            float angle = (float)random.NextDouble() * Mathf.PI * 2f;
            float radius = Mathf.Lerp(3.0f, 21f, Mathf.Sqrt((float)random.NextDouble()));
            Vector3 basePoint = center + new Vector3(Mathf.Cos(angle) * radius, 0, Mathf.Sin(angle) * radius);
            if (survival.closedTent && Vector3.Distance(basePoint, survival.closedTent.transform.position) < 3.2f) continue;
            basePoint.y = terrain.SampleHeight(basePoint) + terrain.transform.position.y + .012f;

            int blades = 3 + random.Next(3);
            for (int blade = 0; blade < blades; blade++)
            {
                float direction = (float)random.NextDouble() * Mathf.PI;
                float width = Mathf.Lerp(.035f, .075f, (float)random.NextDouble());
                float height = Mathf.Lerp(.22f, .48f, (float)random.NextDouble());
                Vector3 right = new Vector3(Mathf.Cos(direction), 0, Mathf.Sin(direction)) * width;
                Vector3 lean = new Vector3(Mathf.Cos(direction + 1.4f), 0, Mathf.Sin(direction + 1.4f)) * height * .16f;
                int first = vertices.Count;
                vertices.Add(basePoint - right);
                vertices.Add(basePoint + right);
                vertices.Add(basePoint + lean + Vector3.up * height + right * .12f);
                vertices.Add(basePoint + lean + Vector3.up * height - right * .12f);
                Color green = Color.Lerp(new Color(.14f,.28f,.055f), new Color(.31f,.48f,.11f), (float)random.NextDouble());
                colors.Add(new Color(green.r, green.g, green.b, 0));
                colors.Add(new Color(green.r, green.g, green.b, 0));
                colors.Add(new Color(green.r, green.g, green.b, 1));
                colors.Add(new Color(green.r, green.g, green.b, 1));
                triangles.AddRange(new[] { first, first+1, first+2, first, first+2, first+3 });
            }
        }

        var mesh = new Mesh { name = "Campsite Wind Grass Mesh", indexFormat = IndexFormat.UInt32 };
        mesh.SetVertices(vertices);
        mesh.SetColors(colors);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.bounds = new Bounds(center, new Vector3(48, 12, 48));

        var field = new GameObject("Wind-swaying campsite grass");
        var filter = field.AddComponent<MeshFilter>(); filter.sharedMesh = mesh;
        var renderer = field.AddComponent<MeshRenderer>();
        var material = new Material(shader);
        material.enableInstancing = true;
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = true;
        ownedObjects.Add(material);
        ownedObjects.Add(mesh);
    }

    void CreateWolf()
    {
        wolf = new GameObject("Wolf | Forest Threat");
        wolf.SetActive(false);
        var coat = MakeWolfMaterial(new Color(.16f,.18f,.17f));
        var dark = MakeWolfMaterial(new Color(.055f,.06f,.06f));
        var muzzle = MakeWolfMaterial(new Color(.34f,.32f,.27f));
        var eyes = MakeWolfMaterial(new Color(1f,.58f,.12f), true);
        MakePart(PrimitiveType.Sphere, "Body", wolf.transform, new Vector3(0,.68f,-.05f), new Vector3(.72f,.58f,1.22f), coat);
        MakePart(PrimitiveType.Sphere, "Shoulders", wolf.transform, new Vector3(0,.78f,.48f), new Vector3(.68f,.67f,.69f), coat);
        MakePart(PrimitiveType.Sphere, "Head", wolf.transform, new Vector3(0,1.12f,.88f), new Vector3(.54f,.49f,.56f), coat);
        MakePart(PrimitiveType.Sphere, "Muzzle", wolf.transform, new Vector3(0,.94f,1.23f), new Vector3(.34f,.25f,.52f), muzzle);
        MakePart(PrimitiveType.Sphere, "Nose", wolf.transform, new Vector3(0,.98f,1.67f), new Vector3(.14f,.12f,.13f), dark);
        MakePart(PrimitiveType.Capsule, "Left ear", wolf.transform, new Vector3(-.22f,1.48f,.73f), new Vector3(.16f,.27f,.16f), dark);
        MakePart(PrimitiveType.Capsule, "Right ear", wolf.transform, new Vector3(.22f,1.48f,.73f), new Vector3(.16f,.27f,.16f), dark);
        MakePart(PrimitiveType.Sphere, "Left eye", wolf.transform, new Vector3(-.23f,1.2f,1.3f), new Vector3(.075f,.07f,.045f), eyes);
        MakePart(PrimitiveType.Sphere, "Right eye", wolf.transform, new Vector3(.23f,1.2f,1.3f), new Vector3(.075f,.07f,.045f), eyes);
        for (int side = -1; side <= 1; side += 2)
            for (int front = -1; front <= 1; front += 2)
            {
                var leg = MakePart(PrimitiveType.Capsule, "Leg", wolf.transform, new Vector3(side*.25f,.35f,front*.68f), new Vector3(.19f,.42f,.2f), dark);
                legs.Add(leg.transform);
                MakePart(PrimitiveType.Sphere, "Paw", wolf.transform, new Vector3(side*.25f,.12f,front*.72f), new Vector3(.22f,.13f,.27f), muzzle);
            }
        var tail = MakePart(PrimitiveType.Capsule, "Tail", wolf.transform, new Vector3(0,.83f,-.94f), new Vector3(.16f,.5f,.16f), dark);
        tail.transform.localRotation = Quaternion.Euler(-48,0,0);
        wolf.transform.localScale = Vector3.one * .75f;

        Vector3 away = playerCamera.position - quest.fire.position;
        away.y = 0;
        if (away.sqrMagnitude < .1f) away = -quest.fire.forward;
        away.Normalize();
        wolfHome = quest.fire.position - away * 25f;
        wolfHome.y = GroundHeight(wolfHome);
        wolf.transform.position = wolfHome;
        wolfAudio = wolf.AddComponent<AudioSource>();
        wolfAudio.spatialBlend = 1; wolfAudio.minDistance = 3; wolfAudio.maxDistance = 45;
        wolfAudio.playOnAwake = false; wolfAudio.volume = .85f;
        wolfCall = CreateWolfCall();
        wolfEating = CreateWolfEatingSound();
        ownedObjects.Add(coat); ownedObjects.Add(dark); ownedObjects.Add(muzzle); ownedObjects.Add(eyes);
    }

    Material MakeWolfMaterial(Color color, bool glow = false)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
        var material = new Material(shader);
        if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", color);
        if (material.HasProperty("_Color")) material.SetColor("_Color", color);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", .12f);
        if (glow && material.HasProperty("_EmissionColor")) { material.EnableKeyword("_EMISSION"); material.SetColor("_EmissionColor", color*1.4f); }
        return material;
    }

    GameObject MakePart(PrimitiveType type, string name, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        var part = GameObject.CreatePrimitive(type);
        part.name = name; part.transform.SetParent(parent, false); part.transform.localPosition = position; part.transform.localScale = scale;
        var collider = part.GetComponent<Collider>(); if (collider) Destroy(collider);
        var renderer = part.GetComponent<Renderer>(); renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On; renderer.receiveShadows = true;
        return part;
    }

    static AudioClip CreateWolfCall()
    {
        const int rate = 22050;
        const float duration = 1.8f;
        int count = Mathf.CeilToInt(rate * duration);
        var data = new float[count];
        var random = new System.Random(3381);
        double phase = 0;
        for (int i = 0; i < count; i++)
        {
            float t = i/(float)rate;
            float normalized = t/duration;
            float envelope = Mathf.SmoothStep(0,1,Mathf.Min(1,normalized*7)) * (1-Mathf.SmoothStep(.56f,1,normalized));
            float frequency = Mathf.Lerp(150,390,Mathf.Sin(normalized*Mathf.PI)) + Mathf.Sin(t*7f)*18f;
            phase += 2*Math.PI*frequency/rate;
            float harmonic = (float)(Math.Sin(phase) + .48*Math.Sin(phase*2.03) + .2*Math.Sin(phase*3.01));
            float noise = (float)(random.NextDouble()*2-1);
            data[i] = Mathf.Clamp((harmonic*.22f + noise*.035f)*envelope, -.8f,.8f);
        }
        var clip = AudioClip.Create("Distant Wolf Howl", count, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip CreateWolfEatingSound()
    {
        const int rate = 22050;
        const float duration = 1.55f;
        int count = Mathf.CeilToInt(rate * duration);
        var data = new float[count];
        var random = new System.Random(7284);
        double phase = 0;
        float filteredNoise = 0;
        float[] crunches = { .12f, .40f, .72f, 1.03f, 1.30f };
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)rate;
            float envelope = Mathf.Clamp01(t * 18f) * (1f - Mathf.SmoothStep(.72f, 1f, t / duration));
            float frequency = 62f + 18f * Mathf.Sin(t * 8f);
            phase += 2 * Math.PI * frequency / rate;
            float growl = (float)(Math.Sin(phase) + .35 * Math.Sin(phase * 1.97));
            float noise = (float)(random.NextDouble() * 2 - 1);
            filteredNoise += (noise - filteredNoise) * .16f;
            float crunchEnvelope = 0;
            foreach (float crunch in crunches)
            {
                float distance = (t - crunch) / .055f;
                crunchEnvelope += Mathf.Exp(-distance * distance * 2f);
            }
            data[i] = Mathf.Clamp((growl * .26f + filteredNoise * crunchEnvelope * .7f + noise * crunchEnvelope * .16f) * envelope, -1f, 1f);
        }
        var clip = AudioClip.Create("Wolf Attack | Original Feeding Effect", count, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    void Update()
    {
        if (!initialized) return;
        if (gameOver) { CheckRestartInput(); return; }

        float fuel = survival.maximumFuel > 0 ? survival.Fuel / survival.maximumFuel : 0;
        if (fuel > .75f && (wolfApproaching || wolfRetreating || attacking))
        {
            attacking = false;
            wolfApproaching = false;
            wolfRetreating = true;
        }
        else if (!attacking && !survival.NightSafe && survival.NightStarted
            && !quest.intro.entrance.parrotVoice.isPlaying
            && !quest.intro.weather.flyingParrot.gameObject.activeSelf
            && fuel <= .75f && !wolfApproaching && !wolfRetreating)
        {
            wolf.SetActive(true);
            wolfApproaching = true;
            nextCall = 0;
            PlayWolfCall();
        }

        if (wolfApproaching || wolfRetreating || attacking) MoveWolf();
        if (!attacking && wolfApproaching && fuel <= .25f)
        {
            attacking = true;
            nextCall = 0;
            PlayWolfCall();
        }
        if (wolfApproaching && Time.time >= nextCall) { PlayWolfCall(); nextCall = Time.time + 12f; }
        AnimateWolf();
        CheckWolfContact();
        UpdateNightEnding();
    }

    void MoveWolf()
    {
        Vector3 target;
        float speed;
        if (wolfRetreating) { target = wolfHome; speed = 1.8f; }
        else
        {
            target = playerCamera.position; target.y = GroundHeight(target);
            speed = attacking ? 4.5f : .9f;
        }
        Vector3 position = wolf.transform.position;
        Vector3 next = Vector3.MoveTowards(position, target, speed*Time.deltaTime);
        next.y = GroundHeight(next);
        wolf.transform.position = next;
        Vector3 facing = target-position; facing.y=0;
        if (facing.sqrMagnitude > .01f) wolf.transform.rotation = Quaternion.Slerp(wolf.transform.rotation, Quaternion.LookRotation(facing), Time.deltaTime*3f);

        if (wolfRetreating && Vector3.Distance(wolf.transform.position,wolfHome)<.4f)
        {
            wolfRetreating=false;
            wolfApproaching=false;
            wolf.SetActive(false);
            survival.OnWolfRetreated();
        }
    }

    void CheckWolfContact()
    {
        if (!wolf || !wolf.activeInHierarchy || wolfRetreating || (!wolfApproaching && !attacking)) return;
        Vector3 toPlayer = playerCamera.position - wolf.transform.position;
        toPlayer.y = 0;
        if (toPlayer.sqrMagnitude <= 2.2f * 2.2f) TriggerGameOver();
    }

    bool IsPlayerInsideOpenTent()
    {
        if (!survival.TentOpen || !survival.openTent || !survival.openTent.activeInHierarchy) return false;
        var renderers = survival.openTent.GetComponentsInChildren<Renderer>(true);
        bool found = false;
        Bounds bounds = default;
        foreach (var renderer in renderers)
        {
            if (!renderer || !renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
            if (!found) { bounds = renderer.bounds; found = true; }
            else bounds.Encapsulate(renderer.bounds);
        }
        return found && bounds.Contains(playerCamera.position);
    }

    void UpdateNightEnding()
    {
        bool insideTent = survival.NightSafe && IsPlayerInsideOpenTent();
        if (insideTent) enteredSafeTent = true;

        if (insideTent && !slept && !sleeping)
        {
            EnsureSleepPrompt();
            sleepPromptCanvas.SetActive(true);
            if (!sleepPromptReady)
            {
                ChooseSleepButton();
                sleepPromptReady = true;
                sleepButtonArmed = false;
            }
            sleepPromptText.text = $"Press the {sleepButtonLabel} button to sleep.";
            if (!sleepButtonArmed)
            {
                if (!IsSleepButtonPressed()) sleepButtonArmed = true;
            }
            else if (IsSleepButtonPressed()) BeginSleep();
        }
        else if (sleepPromptCanvas && !sleeping) sleepPromptCanvas.SetActive(false);

        if (sleeping) UpdateSleepSequence();
        if (slept && enteredSafeTent && !insideTent && !morningGreetingStarted)
        {
            morningGreetingStarted = true;
            survival.BeginSunrise();
            if (guide) guide.ShowMorningGreeting(guide.morningClip);
        }
    }

    void ChooseSleepButton()
    {
        int choice = UnityEngine.Random.Range(0, 4);
        sleepButtonLeft = choice < 2;
        sleepButtonControl = choice % 2 == 0 ? "primaryButton" : "secondaryButton";
        sleepButtonLabel = choice switch { 0 => "X", 1 => "Y", 2 => "A", _ => "B" };
    }

    bool IsSleepButtonPressed()
    {
        bool controllerPressed = CampsiteXRInput.Pressed(sleepButtonLeft, sleepButtonControl);
        if (Keyboard.current == null) return controllerPressed;
        bool keyboardPressed = sleepButtonLabel switch
        {
            "A" => Keyboard.current.aKey.isPressed,
            "B" => Keyboard.current.bKey.isPressed,
            "X" => Keyboard.current.xKey.isPressed,
            _ => Keyboard.current.yKey.isPressed
        };
        return controllerPressed || keyboardPressed;
    }

    void EnsureSleepPrompt()
    {
        if (sleepPromptCanvas) return;
        sleepPromptCanvas = new GameObject("Sleep Prompt", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        sleepPromptCanvas.transform.SetParent(playerCamera, false);
        sleepPromptCanvas.transform.localPosition = new Vector3(0, -.28f, 1.55f);
        sleepPromptCanvas.transform.localRotation = Quaternion.identity;
        sleepPromptCanvas.transform.localScale = Vector3.one * .0012f;
        var canvas = sleepPromptCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace; canvas.worldCamera = playerCamera.GetComponent<Camera>();
        canvas.overrideSorting = true; canvas.sortingOrder = 1200;
        var rect = sleepPromptCanvas.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(1000, 180);
        var panel = new GameObject("Prompt Panel", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        panel.transform.SetParent(sleepPromptCanvas.transform, false);
        var panelRect = panel.GetComponent<RectTransform>(); panelRect.anchorMin = Vector2.zero; panelRect.anchorMax = Vector2.one; panelRect.offsetMin = Vector2.zero; panelRect.offsetMax = Vector2.zero;
        panel.GetComponent<Image>().color = new Color(.018f, .035f, .03f, .88f);
        var textObject = new GameObject("Prompt Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(sleepPromptCanvas.transform, false);
        var textRect = textObject.GetComponent<RectTransform>(); textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one; textRect.offsetMin = new Vector2(30, 15); textRect.offsetMax = new Vector2(-30, -15);
        sleepPromptText = textObject.GetComponent<TextMeshProUGUI>();
        sleepPromptText.alignment = TextAlignmentOptions.Center; sleepPromptText.fontSize = 42; sleepPromptText.color = Color.white;
        sleepPromptText.fontStyle = FontStyles.Bold; sleepPromptText.textWrappingMode = TextWrappingModes.Normal;
        sleepPromptCanvas.SetActive(false);
    }

    void BeginSleep()
    {
        sleeping = true;
        sleepPromptCanvas.SetActive(false);
        EnsureSleepFade();
        sleepFadeCanvas.SetActive(true);
        sleepFadeGroup.alpha = 0;
        previousTimeScale = Time.timeScale;
        Time.timeScale = 0;
        sleepStartedAt = Time.unscaledTime;
        if (survival.sleepAudio && sleepAudioSource) sleepAudioSource.PlayOneShot(survival.sleepAudio);
    }

    void EnsureSleepFade()
    {
        if (sleepFadeCanvas) return;
        sleepFadeCanvas = new GameObject("Sleep Fade", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        sleepFadeCanvas.transform.SetParent(playerCamera, false);
        sleepFadeCanvas.transform.localPosition = new Vector3(0, 0, .55f);
        sleepFadeCanvas.transform.localRotation = Quaternion.identity;
        sleepFadeCanvas.transform.localScale = Vector3.one * .003f;
        var canvas = sleepFadeCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace; canvas.worldCamera = playerCamera.GetComponent<Camera>();
        canvas.overrideSorting = true; canvas.sortingOrder = 30000;
        var rect = sleepFadeCanvas.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(1800, 1200);
        var cover = new GameObject("Blackout", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        cover.transform.SetParent(sleepFadeCanvas.transform, false);
        var coverRect = cover.GetComponent<RectTransform>(); coverRect.anchorMin = Vector2.zero; coverRect.anchorMax = Vector2.one; coverRect.offsetMin = Vector2.zero; coverRect.offsetMax = Vector2.zero;
        cover.GetComponent<Image>().color = Color.black;
        sleepFadeGroup = sleepFadeCanvas.GetComponent<CanvasGroup>(); sleepFadeGroup.alpha = 0;
        sleepAudioSource = sleepFadeCanvas.AddComponent<AudioSource>();
        sleepAudioSource.playOnAwake = false; sleepAudioSource.spatialBlend = 0; sleepAudioSource.ignoreListenerPause = true;
        sleepFadeCanvas.SetActive(false);
    }

    void UpdateSleepSequence()
    {
        const float fadeDuration = 2f;
        const float darkDuration = 10f;
        float elapsed = Time.unscaledTime - sleepStartedAt;
        if (elapsed < fadeDuration) sleepFadeGroup.alpha = Mathf.Clamp01(elapsed / fadeDuration);
        else if (elapsed < fadeDuration + darkDuration) sleepFadeGroup.alpha = 1;
        else if (elapsed < fadeDuration + darkDuration + fadeDuration)
            sleepFadeGroup.alpha = 1 - Mathf.Clamp01((elapsed - fadeDuration - darkDuration) / fadeDuration);
        else
        {
            sleepFadeGroup.alpha = 0;
            sleepFadeCanvas.SetActive(false);
            sleeping = false; slept = true;
            Time.timeScale = previousTimeScale;
        }
    }

    void AnimateWolf()
    {
        if (!wolf || !wolf.activeSelf) return;
        float stride = attacking ? 13f : wolfApproaching || wolfRetreating ? 6f : 0;
        for (int i=0;i<legs.Count;i++) legs[i].localRotation=Quaternion.Euler(Mathf.Sin(Time.time*stride+i*Mathf.PI)*20f,0,0);
        wolf.transform.position += Vector3.up*(Mathf.Sin(Time.time*stride*2f)*.018f);
    }

    void PlayWolfCall()
    {
        if (wolfAudio && wolfCall) wolfAudio.PlayOneShot(wolfCall, 1.3f);
    }

    float GroundHeight(Vector3 point)
    {
        foreach (var terrain in Terrain.activeTerrains)
        {
            var local=point-terrain.transform.position;
            var size=terrain.terrainData.size;
            if(local.x>=0 && local.z>=0 && local.x<=size.x*terrain.transform.lossyScale.x && local.z<=size.z*terrain.transform.lossyScale.z)
                return terrain.SampleHeight(point)+terrain.transform.position.y;
        }
        if(Physics.Raycast(point+Vector3.up*200f,Vector3.down,out var hit,500f,~0,QueryTriggerInteraction.Ignore)) return hit.point.y;
        return quest.fire.position.y;
    }

    void TriggerGameOver()
    {
        if (gameOver) return;
        gameOver=true;
        if (wolfAudio)
        {
            wolfAudio.Stop();
            if (wolfEating) wolfAudio.PlayOneShot(wolfEating, 1.3f);
        }
        quest.enabled=false;
        survival.enabled=false;
        foreach (var behaviour in FindObjectsByType<Behaviour>(FindObjectsInactive.Include,FindObjectsSortMode.None))
        {
            string name=behaviour.GetType().Name;
            if (name.Contains("Locomotion") || name.Contains("TeleportationProvider") || name.Contains("ContinuousMoveProvider")) behaviour.enabled=false;
        }
        Time.timeScale=0;
        ShowGameOverScreen();
    }

    void ShowGameOverScreen()
    {
        var canvasObject=new GameObject("Wolf Game Over",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
        gameOverCanvas=canvasObject;
        canvasObject.transform.SetParent(playerCamera,false);
        canvasObject.transform.localPosition=new Vector3(0,0,1.2f);
        canvasObject.transform.localRotation=Quaternion.identity;
        canvasObject.transform.localScale=Vector3.one*.0025f;
        var canvas=canvasObject.GetComponent<Canvas>(); canvas.renderMode=RenderMode.WorldSpace; canvas.worldCamera=playerCamera.GetComponent<Camera>();
        var rect=canvasObject.GetComponent<RectTransform>(); rect.sizeDelta=new Vector2(1600,900);
        var background=new GameObject("Dark overlay",typeof(RectTransform),typeof(CanvasRenderer),typeof(Image));
        background.transform.SetParent(canvasObject.transform,false);
        var backgroundRect=background.GetComponent<RectTransform>(); backgroundRect.anchorMin=Vector2.zero; backgroundRect.anchorMax=Vector2.one; backgroundRect.offsetMin=Vector2.zero; backgroundRect.offsetMax=Vector2.zero;
        background.GetComponent<Image>().color=new Color(.025f,.006f,.012f,.86f);

        var wastedObject=new GameObject("Wasted title",typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));
        wastedObject.transform.SetParent(canvasObject.transform,false);
        var wastedRect=wastedObject.GetComponent<RectTransform>();
        wastedRect.anchorMin=new Vector2(.05f,.46f); wastedRect.anchorMax=new Vector2(.95f,.76f);
        wastedRect.offsetMin=Vector2.zero; wastedRect.offsetMax=Vector2.zero;
        var wasted=wastedObject.GetComponent<TextMeshProUGUI>();
        wasted.text="WASTED"; wasted.alignment=TextAlignmentOptions.Center; wasted.fontSize=166;
        wasted.color=new Color(.88f,.82f,.82f); wasted.fontStyle=FontStyles.Bold;
        wasted.textWrappingMode=TextWrappingModes.NoWrap;

        var subtitleObject=new GameObject("Death subtitle",typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));
        subtitleObject.transform.SetParent(canvasObject.transform,false);
        var subtitleRect=subtitleObject.GetComponent<RectTransform>();
        subtitleRect.anchorMin=new Vector2(.08f,.31f); subtitleRect.anchorMax=new Vector2(.92f,.44f);
        subtitleRect.offsetMin=Vector2.zero; subtitleRect.offsetMax=Vector2.zero;
        var subtitle=subtitleObject.GetComponent<TextMeshProUGUI>();
        subtitle.text="THE WOLF CAUGHT YOU"; subtitle.alignment=TextAlignmentOptions.Center;
        subtitle.fontSize=48; subtitle.color=new Color(1f,.48f,.48f); subtitle.fontStyle=FontStyles.Bold;
        subtitle.textWrappingMode=TextWrappingModes.NoWrap;

        var restartObject=new GameObject("Restart instruction",typeof(RectTransform),typeof(CanvasRenderer),typeof(TextMeshProUGUI));
        restartObject.transform.SetParent(canvasObject.transform,false);
        var restartRect=restartObject.GetComponent<RectTransform>();
        restartRect.anchorMin=new Vector2(.08f,.12f); restartRect.anchorMax=new Vector2(.92f,.25f);
        restartRect.offsetMin=Vector2.zero; restartRect.offsetMax=Vector2.zero;
        var restart=restartObject.GetComponent<TextMeshProUGUI>();
        restart.text="Squeeze either controller trigger to restart"; restart.alignment=TextAlignmentOptions.Center;
        restart.fontSize=34; restart.color=new Color(.85f,.82f,.82f);
        restart.textWrappingMode=TextWrappingModes.NoWrap;
    }

    void CheckRestartInput()
    {
        float left=CampsiteXRInput.Value(true,"trigger"), right=CampsiteXRInput.Value(false,"trigger");
        if (!restartArmed) { if(left<.2f && right<.2f) restartArmed=true; return; }
        bool restart=left>.75f || right>.75f || (Keyboard.current!=null && Keyboard.current.rKey.wasPressedThisFrame);
        if (!restart) return;
        Time.timeScale=1;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    void OnDestroy()
    {
        if (Time.timeScale==0 && gameOver) Time.timeScale=1;
        else if (Time.timeScale==0 && sleeping) Time.timeScale=previousTimeScale>0 ? previousTimeScale : 1;
        foreach (var owned in ownedObjects) if(owned) Destroy(owned);
        if (wolfCall) Destroy(wolfCall);
        if (wolfEating) Destroy(wolfEating);
    }
}
