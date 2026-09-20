using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using Object = UnityEngine.Object;

/// <summary>Builds the authored entrance once. Afterwards all objects are editable in the scene.</summary>
public static class BridgeEntranceBuilder
{
    const string Folder = "Assets/Scene1";
    const string RootName = "Scene 1 - Bridge Welcome";

    [InitializeOnLoadMethod]
    static void Prepare()
    {
        EditorApplication.delayCall += () =>
        {
            if (!EditorApplication.isPlayingOrWillChangePlaymode &&
                EditorSceneManager.GetActiveScene().path == "Assets/NightParkDigitalTwin.unity" &&
                !GameObject.Find(RootName) && Clip("ParrotWelcome")) Build();
        };
    }

    [MenuItem("Tools/Nature Project/Build Bridge Entrance")]
    public static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.path != "Assets/NightParkDigitalTwin.unity" || EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Open NightParkDigitalTwin outside Play mode.");
        if (GameObject.Find(RootName)) { Debug.Log("Bridge entrance already exists; edit its scene objects directly."); return; }
        var rig = GameObject.Find("Nature XR Player").GetComponent<XROrigin>();
        var bridge = scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>())
            .First(t => t.name == "Bridge (1)");
        var deck = bridge.GetComponent<MeshFilter>();
        if (!deck || !Clip("Water") || !Clip("WoodStep1")) throw new InvalidOperationException("Bridge or entrance audio is missing.");
        var bounds = deck.sharedMesh.bounds;
        var axis = bridge.forward;
        // The original player was on the campsite bank. Start at the opposite endpoint.
        if (Vector3.Dot(rig.transform.position - bridge.position, axis) < 0) axis = -axis;
        var centre = bridge.TransformPoint(bounds.center);
        float halfLength = bounds.extents.z * bridge.lossyScale.z;
        var entry = Ground(centre - axis * (halfLength + 6));
        var landing = Ground(centre + axis * (halfLength + 4));
        var facing = Quaternion.LookRotation(axis, Vector3.up);
        Undo.RecordObject(rig.transform, "Set bridge entrance spawn");
        rig.transform.SetPositionAndRotation(entry + Vector3.up * 0.12f, facing);
        rig.Camera.nearClipPlane = 0.05f;
        var controller = rig.GetComponent<CharacterController>();
        controller.radius = 0.25f;
        controller.stepOffset = 0.3f;

        var root = new GameObject(RootName);
        Undo.RegisterCreatedObjectUndo(root, "Create bridge welcome experience");
        root.transform.SetPositionAndRotation(entry, facing);
        var sequence = root.AddComponent<BridgeEntranceSequence>();
        sequence.player = rig;
        var arrival = new GameObject("Campsite Landing").transform;
        arrival.SetParent(root.transform);
        arrival.SetPositionAndRotation(landing + Vector3.up * 0.12f, facing);
        sequence.arrival = arrival;

        // Static mesh collision follows the existing planks, including their curved profile.
        foreach (var mesh in bridge.GetComponentsInChildren<MeshFilter>())
        {
            if (!mesh.GetComponent<Collider>())
            {
                var collider = Undo.AddComponent<MeshCollider>(mesh.gameObject);
                collider.sharedMesh = mesh.sharedMesh;
            }
        }
        if (!bridge.GetComponent<BridgeFootstepSurface>()) Undo.AddComponent<BridgeFootstepSurface>(bridge.gameObject);
        foreach (var area in Object.FindObjectsByType<TeleportationArea>())
        {
            Undo.RecordObject(area, "Restrict teleport slopes");
            area.filterSelectionByHitNormal = true;
            area.upNormalToleranceDegrees = 35;
        }

        Directory.CreateDirectory(Folder + "/Materials");
        Directory.CreateDirectory(Folder + "/Meshes");
        var bark = Material("Warm Cedar", new Color(0.23f, 0.12f, 0.065f));
        var red = Material("Parrot Scarlet", new Color(0.78f, 0.07f, 0.04f));
        var blue = Material("Parrot Blue", new Color(0.035f, 0.25f, 0.62f));
        var gold = Material("Parrot Gold", new Color(1, 0.67f, 0.12f));
        var cream = Material("Parrot Ivory", new Color(1, 0.92f, 0.73f));
        var black = Material("Parrot Charcoal", new Color(0.035f, 0.04f, 0.045f));
        var perch = new GameObject("Parrot Perch").transform;
        perch.SetParent(root.transform, false);
        perch.localPosition = new Vector3(1.65f, 0, 2.3f);
        perch.position = Ground(perch.position);
        Cube("Perch post", perch, new Vector3(0, 0.6f, 0), new Vector3(0.12f, 1.2f, 0.12f), bark);
        Cube("Perch branch", perch, new Vector3(0, 1.2f, 0), new Vector3(0.65f, 0.07f, 0.09f), bark);
        var bird = new GameObject("Scarlet Parrot").transform;
        bird.SetParent(perch, false);
        bird.localPosition = new Vector3(0, 1.23f, 0);
        bird.localRotation = Quaternion.Euler(0, 200, 0);
        Ellipsoid("Body", bird, new Vector3(0, 0.24f, 0), new Vector3(0.23f, 0.38f, 0.24f), red);
        Ellipsoid("Left wing", bird, new Vector3(-0.14f, 0.21f, -0.035f), new Vector3(0.11f, 0.3f, 0.2f), blue);
        Ellipsoid("Right wing", bird, new Vector3(0.14f, 0.21f, -0.035f), new Vector3(0.11f, 0.3f, 0.2f), blue);
        Ellipsoid("Left shoulder", bird, new Vector3(-0.125f, 0.32f, 0), new Vector3(0.09f, 0.12f, 0.2f), gold);
        Ellipsoid("Right shoulder", bird, new Vector3(0.125f, 0.32f, 0), new Vector3(0.09f, 0.12f, 0.2f), gold);
        for (int i = -1; i <= 1; i++)
        {
            var tail = Ellipsoid("Tail " + i, bird, new Vector3(i * 0.055f, -0.04f, -0.16f), new Vector3(0.065f, 0.45f, 0.07f), i == 0 ? red : blue);
            tail.localRotation = Quaternion.Euler(28, 0, i*8);
        }
        Ellipsoid("Left foot", bird, new Vector3(-0.07f, 0.015f, 0.025f), new Vector3(0.07f, 0.035f, 0.12f), black);
        Ellipsoid("Right foot", bird, new Vector3(0.07f, 0.015f, 0.025f), new Vector3(0.07f, 0.035f, 0.12f), black);
        var head = new GameObject("Animated Head").transform;
        head.SetParent(bird, false); head.localPosition = new Vector3(0, 0.48f, 0.035f);
        Ellipsoid("Head", head, Vector3.zero, new Vector3(0.24f, 0.25f, 0.23f), red);
        for (int side = -1; side <= 1; side += 2)
        {
            Ellipsoid("Ivory cheek " + side, head, new Vector3(side*0.1f, 0, 0.045f), new Vector3(0.055f, 0.15f, 0.14f), cream);
            Ellipsoid("Eye " + side, head, new Vector3(side*0.129f, 0.027f, 0.065f), new Vector3(0.022f, 0.038f, 0.038f), black);
        }
        Ellipsoid("Upper beak", head, new Vector3(0, -0.015f, 0.14f), new Vector3(0.12f, 0.12f, 0.17f), cream);
        var beak = Ellipsoid("Animated lower beak", head, new Vector3(0, -0.07f, 0.135f), new Vector3(0.09f, 0.065f, 0.14f), black);
        sequence.parrotHead = head; sequence.parrotBeak = beak;
        sequence.parrotVoice = Sound("Parrot Greeting", head, Clip("ParrotWelcome"), 0.95f, false, true, 3, 20);
        sequence.parrotVoice.pitch = 1.12f;
        sequence.parrotVoice.playOnAwake = false;

        var sign = Canvas("Bridge Choice Sign", root.transform, new Vector3(-0.65f, 1.45f, 2.55f), new Vector2(680, 430), 0.0028f);
        sign.worldCamera = rig.Camera;
        sign.gameObject.AddComponent<GraphicRaycaster>();
        sign.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
        var board = Image("Dark green board", sign.transform, Vector2.zero, new Vector2(680,430), new Color(0.035f,0.105f,0.085f,1));
        board.raycastTarget = false;
        Label("Eyebrow", sign.transform, "01  /  THE BRIDGE", new Vector2(0,165), new Vector2(610,40), 24, new Color(0.92f,0.72f,0.37f));
        Label("Title", sign.transform, "Your adventure starts here", new Vector2(0,108), new Vector2(610,64), 34, Color.white);
        sequence.status = Label("Status", sign.transform, "How would you like to cross?", new Vector2(0,48), new Vector2(610,60), 24, new Color(0.8f,0.89f,0.82f));
        sequence.walkButton = Button("Walk the bridge", sign.transform, new Vector2(-158,-45), new Color(0.83f,0.67f,0.33f), new Color(0.06f,0.13f,0.09f));
        sequence.teleportButton = Button("Teleport across", sign.transform, new Vector2(158,-45), new Color(0.17f,0.4f,0.31f), Color.white);
        Label("Instructions", sign.transform, "Point and select an option\nDesktop: click a button, then use WASD", new Vector2(0,-143), new Vector2(610,70), 21, new Color(0.72f,0.8f,0.75f));
        Cube("Sign left post", root.transform, new Vector3(-1.28f,0.55f,2.58f), new Vector3(0.085f,1.1f,0.085f), bark);
        Cube("Sign right post", root.transform, new Vector3(-0.02f,0.55f,2.58f), new Vector3(0.085f,1.1f,0.085f), bark);
        var speech = Canvas("Parrot Subtitles", root.transform, new Vector3(1.65f,2.45f,2.35f), new Vector2(540,180), 0.0025f);
        Image("Subtitle background", speech.transform, Vector2.zero, new Vector2(540,180), new Color(0.035f,0.105f,0.085f,0.96f)).raycastTarget = false;
        sequence.subtitle = Label("Spoken greeting", speech.transform, BridgeEntranceSequence.Greeting, Vector2.zero, new Vector2(492,150), 23, Color.white);

        var fadeCanvas = Canvas("Comfort Fade", rig.Camera.transform, new Vector3(0,0,0.12f), new Vector2(4,4), 1);
        fadeCanvas.sortingOrder = 32767;
        sequence.fade = Image("Fade", fadeCanvas.transform, Vector2.zero, new Vector2(4,4), Color.clear);
        sequence.fade.raycastTarget = false;
        var eventSystem = Object.FindAnyObjectByType<EventSystem>();
        if (!eventSystem) eventSystem = new GameObject("Entrance Event System", typeof(EventSystem)).GetComponent<EventSystem>();
        if (!eventSystem.GetComponent<XRUIInputModule>())
        {
            foreach (var old in eventSystem.GetComponents<BaseInputModule>()) old.enabled = false;
            eventSystem.gameObject.AddComponent<XRUIInputModule>();
        }
        var module = eventSystem.GetComponent<XRUIInputModule>();
        module.enableMouseInput = true; module.enableXRInput = true; module.enableBuiltinActionsAsFallback = true;

        var wind = Sound("Wind in trees", root.transform, Clip("Wind"), 0.12f, true, false, 1, 50);
        var water = Sound("Water below bridge", root.transform, Clip("Water"), 0.25f, true, true, 15, 100);
        water.transform.position = centre - Vector3.up*2;
        var birds = Sound("Woodland birds", root.transform, Clip("WoodlandBirds"), 0.2f, true, true, 8, 65);
        birds.transform.position = entry + root.transform.right*12 + Vector3.up*5;
        sequence.ambience = new[] { wind, water, birds };
        var footsteps = rig.gameObject.GetComponent<SurfaceFootsteps>() ?? rig.gameObject.AddComponent<SurfaceFootsteps>();
        footsteps.player = rig;
        footsteps.source = Sound("Player Footsteps", rig.transform, null, 0.45f, false, false, 1, 10);
        footsteps.source.playOnAwake = false;
        footsteps.grass = Enumerable.Range(1,3).Select(i => Clip("GrassStep"+i)).ToArray();
        footsteps.wood = Enumerable.Range(1,3).Select(i => Clip("WoodStep"+i)).ToArray();
        EditorSceneManager.MarkSceneDirty(scene);
        AssetDatabase.SaveAssets();
        EditorSceneManager.SaveScene(scene);
        Selection.activeGameObject = root;
        File.WriteAllText("Temp/BridgeEntranceBuild.txt", $"Entry={entry}\nLanding={landing}\nBridge centre={centre}\nForward={axis}\nVoice={sequence.parrotVoice.clip.length}s\nBuilt and saved {DateTime.Now}\n");
        Debug.Log("Bridge entrance saved: parrot greeting, two choices, spatial ambience and grass/wood footsteps.");
    }

    static Vector3 Ground(Vector3 point)
    {
        foreach (var terrain in Object.FindObjectsByType<Terrain>())
        {
            var p = point - terrain.transform.position; var size = terrain.terrainData.size;
            if (p.x >= 0 && p.z >= 0 && p.x <= size.x && p.z <= size.z)
                point.y = terrain.SampleHeight(point) + terrain.transform.position.y;
        }
        return point;
    }
    static AudioClip Clip(string name) => AssetDatabase.LoadAssetAtPath<AudioClip>(Folder+"/Audio/"+name+".wav");
    static Material Material(string name, Color color)
    {
        var path = Folder+"/Materials/"+name+".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (!material) { material = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(material,path); }
        material.color = color; material.SetFloat("_Smoothness",0.15f); return material;
    }
    static void Cube(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube); cube.name=name;
        cube.transform.SetParent(parent,false); cube.transform.localPosition=position; cube.transform.localScale=scale;
        cube.GetComponent<Renderer>().sharedMaterial=material;
    }
    static Transform Ellipsoid(string name, Transform parent, Vector3 position, Vector3 scale, Material material)
    {
        var path=Folder+"/Meshes/LowPolyBird.mesh";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (!mesh)
        {
            const int rings=8, sides=12;
            var vertices=new System.Collections.Generic.List<Vector3>();
            var triangles=new System.Collections.Generic.List<int>();
            for(int r=0;r<=rings;r++) for(int s=0;s<=sides;s++)
            {
                float phi=Mathf.PI*r/rings, theta=Mathf.PI*2*s/sides;
                vertices.Add(new Vector3(Mathf.Sin(phi)*Mathf.Cos(theta),Mathf.Cos(phi),Mathf.Sin(phi)*Mathf.Sin(theta))*0.5f);
            }
            for(int r=0;r<rings;r++) for(int s=0;s<sides;s++)
            { int a=r*(sides+1)+s,b=a+sides+1; triangles.AddRange(new[]{a,a+1,b,a+1,b+1,b}); }
            mesh=new Mesh{name="Low poly parrot ellipsoid"}; mesh.SetVertices(vertices); mesh.SetTriangles(triangles,0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh,path);
        }
        var part=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));
        part.transform.SetParent(parent,false); part.transform.localPosition=position; part.transform.localScale=scale;
        part.GetComponent<MeshFilter>().sharedMesh=mesh; part.GetComponent<MeshRenderer>().sharedMaterial=material;
        return part.transform;
    }
    static Canvas Canvas(string name, Transform parent, Vector3 position, Vector2 size, float scale)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Canvas)); go.transform.SetParent(parent,false);
        go.transform.localPosition=position; go.transform.localScale=Vector3.one*scale;
        ((RectTransform)go.transform).sizeDelta=size; var canvas=go.GetComponent<Canvas>(); canvas.renderMode=RenderMode.WorldSpace; return canvas;
    }
    static Image Image(string name, Transform parent, Vector2 position, Vector2 size, Color color)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Image)); go.transform.SetParent(parent,false);
        var rt=(RectTransform)go.transform; rt.anchoredPosition=position; rt.sizeDelta=size;
        var image=go.GetComponent<Image>(); image.color=color; return image;
    }
    static Text Label(string name, Transform parent, string content, Vector2 position, Vector2 size, int fontSize, Color color)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Text)); go.transform.SetParent(parent,false);
        var rt=(RectTransform)go.transform; rt.anchoredPosition=position; rt.sizeDelta=size;
        var text=go.GetComponent<Text>(); text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.text=content; text.fontSize=fontSize; text.color=color; text.alignment=TextAnchor.MiddleCenter; text.raycastTarget=false;
        return text;
    }
    static Button Button(string label, Transform parent, Vector2 position, Color background, Color textColor)
    {
        var image=Image(label,parent,position,new Vector2(292,82),background);
        var button=image.gameObject.AddComponent<Button>(); button.targetGraphic=image;
        var colors=button.colors; colors.highlightedColor=new Color(1.15f,1.15f,1.15f); colors.pressedColor=new Color(0.75f,0.75f,0.75f); button.colors=colors;
        Label("Label",image.transform,label,Vector2.zero,new Vector2(275,70),25,textColor); return button;
    }
    static AudioSource Sound(string name, Transform parent, AudioClip clip, float volume, bool loop, bool spatial, float min, float max)
    {
        var go=new GameObject(name); go.transform.SetParent(parent,false); var source=go.AddComponent<AudioSource>();
        source.clip=clip; source.volume=volume; source.loop=loop; source.playOnAwake=loop;
        source.spatialBlend=spatial?1:0; source.minDistance=min; source.maxDistance=max;
        source.rolloffMode=AudioRolloffMode.Linear; source.dopplerLevel=0; return source;
    }
}
