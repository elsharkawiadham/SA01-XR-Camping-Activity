using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering;

public static class BridgeWeatherBuilder
{
    [MenuItem("Tools/Nature Project/Refine Weather Framing")]
    public static void Refine()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) return;
        var w=Object.FindAnyObjectByType<BridgeWeatherSequence>(); if(!w) return;
        var bird=w.flyingParrot;
        var renderers=bird.GetComponentsInChildren<Renderer>(true);
        var bounds=renderers[0].bounds; foreach(var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        bird.localScale*=0.5f/bounds.size.y;
        bounds=renderers[0].bounds; foreach(var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        bird.position+=w.entrance.player.Camera.transform.TransformPoint(new Vector3(-0.65f,0.43f,1.8f))-bounds.center;
        var panel=w.warningSubtitle.transform.parent;
        panel.localPosition=new Vector3(-0.6f,0.03f,2);
        panel.localScale=Vector3.one*0.002f;
        w.warningSubtitle.fontSize=34;
        var main=w.rain.main; main.startSize=0.008f;
        EditorSceneManager.MarkSceneDirty(w.gameObject.scene); EditorSceneManager.SaveScene(w.gameObject.scene);
    }
    [MenuItem("Tools/Nature Project/Build Bridge Weather")]
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) return;
        var entry=Object.FindAnyObjectByType<BridgeEntranceSequence>();
        if(!entry || Object.FindAnyObjectByType<BridgeWeatherSequence>()) return;
        var bridge=Object.FindObjectsByType<MeshFilter>().First(m=>m.name=="Bridge (1)");
        var fire=Object.FindObjectsByType<Transform>().First(t=>t.name=="Campfire Lit");
        Directory.CreateDirectory("Backups");
        File.Copy(entry.gameObject.scene.path,"Backups/BeforeWeather-"+System.DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity");
        var root=new GameObject("Bridge Weather - 20 Second Shower");
        Undo.RegisterCreatedObjectUndo(root,"Build bridge weather");
        var weather=root.AddComponent<BridgeWeatherSequence>();
        weather.entrance=entry; weather.stormDelay=3; weather.rainDuration=20;
        var direction=(entry.arrival.position-entry.player.transform.position); direction.y=0; direction.Normalize();
        var bounds=bridge.sharedMesh.bounds;
        float end=Vector3.Dot(bridge.transform.forward,direction)>0 ? bounds.max.z : bounds.min.z;
        weather.farBridgeEdge=Child("Far Bridge Crossing",root.transform);
        weather.farBridgeEdge.position=bridge.transform.TransformPoint(new Vector3(bounds.center.x,bounds.center.y,end))+direction*0.15f;
        weather.farBridgeEdge.rotation=Quaternion.LookRotation(direction);

        weather.cloudField=Child("Moving Grey Clouds",root.transform);
        weather.cloudField.position=weather.farBridgeEdge.position+Vector3.up*28;
        var cloudMat=SavedMaterial("Storm Cloud", "Universal Render Pipeline/Lit",new Color(0.36f,0.39f,0.43f));
        for(int x=-3;x<=3;x++) for(int z=-3;z<=3;z++)
        {
            var puff=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            puff.name="Grey cloud lobe"; puff.transform.SetParent(weather.cloudField,false);
            puff.transform.localPosition=new Vector3(x*16,(x*x+z*z)%3,z*16);
            puff.transform.localScale=new Vector3(26,7,25);
            Object.DestroyImmediate(puff.GetComponent<Collider>());
            var renderer=puff.GetComponent<Renderer>(); renderer.sharedMaterial=cloudMat;
            renderer.shadowCastingMode=ShadowCastingMode.Off; renderer.receiveShadows=false;
        }
        var rainObject=Child("Local Rain",root.transform).gameObject;
        rainObject.transform.rotation=Quaternion.Euler(90,0,0);
        weather.rain=rainObject.AddComponent<ParticleSystem>();
        var rain=weather.rain; rain.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var main=rain.main; main.loop=true; main.playOnAwake=false; main.startLifetime=1.1f;
        main.startSpeed=12; main.startSize=0.025f; main.maxParticles=1000; main.simulationSpace=ParticleSystemSimulationSpace.World;
        main.startColor=new Color(0.7f,0.8f,0.9f,0.65f);
        var emission=rain.emission; emission.rateOverTime=650;
        var shape=rain.shape; shape.shapeType=ParticleSystemShapeType.Box; shape.scale=new Vector3(18,18,0.1f);
        var collision=rain.collision; collision.enabled=true; collision.type=ParticleSystemCollisionType.World;
        collision.mode=ParticleSystemCollisionMode.Collision3D; collision.quality=ParticleSystemCollisionQuality.Low;
        collision.lifetimeLoss=1; collision.collidesWith=~(1<<2);
        var rainMat=SavedMaterial("Rain Drops","Universal Render Pipeline/Particles/Unlit",Color.white);
        rainMat.SetFloat("_Surface",1); rainMat.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);
        rainMat.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha); rainMat.SetFloat("_ZWrite",0);
        rainMat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); rainMat.renderQueue=3000;
        var particles=rain.GetComponent<ParticleSystemRenderer>(); particles.sharedMaterial=rainMat;
        particles.renderMode=ParticleSystemRenderMode.Stretch; particles.velocityScale=0.035f; particles.lengthScale=3;
        particles.shadowCastingMode=ShadowCastingMode.Off;
        weather.rainAudio=root.AddComponent<AudioSource>(); weather.rainAudio.clip=Clip("Rain");
        weather.rainAudio.loop=true; weather.rainAudio.playOnAwake=false; weather.rainAudio.volume=0;

        var camera=entry.player.Camera.transform;
        var bird=Object.Instantiate(entry.parrotHead.parent.gameObject,camera).transform;
        bird.name="Flying Weather Parrot"; bird.localPosition=new Vector3(-0.65f,0.25f,1.7f);
        bird.localRotation=Quaternion.Euler(0,180,0); bird.localScale=Vector3.one*0.7f;
        foreach(var source in bird.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(source);
        weather.flyingParrot=bird; weather.leftWing=bird.Find("Left wing"); weather.rightWing=bird.Find("Right wing");
        weather.flyingVoice=bird.gameObject.AddComponent<AudioSource>(); weather.flyingVoice.clip=Clip("ParrotRainWarning");
        weather.flyingVoice.playOnAwake=false; weather.flyingVoice.pitch=1.12f; weather.flyingVoice.volume=0.95f;
        weather.flyingVoice.spatialBlend=0.5f; weather.flyingVoice.minDistance=2; weather.flyingVoice.maxDistance=10;
        var panel=new GameObject("Weather Subtitle",typeof(RectTransform),typeof(Canvas),typeof(Image));
        panel.transform.SetParent(camera,false); panel.transform.localPosition=new Vector3(-0.38f,0.07f,1.8f);
        panel.transform.localScale=Vector3.one*0.0015f;
        panel.GetComponent<RectTransform>().sizeDelta=new Vector2(600,125);
        var canvas=panel.GetComponent<Canvas>(); canvas.renderMode=RenderMode.WorldSpace; canvas.worldCamera=entry.player.Camera;
        var background=panel.GetComponent<Image>(); background.color=new Color(0.025f,0.045f,0.06f,0.85f); background.raycastTarget=false;
        var label=new GameObject("Warning Text",typeof(RectTransform),typeof(Text)); label.transform.SetParent(panel.transform,false);
        var rect=label.GetComponent<RectTransform>(); rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one;
        rect.offsetMin=new Vector2(18,10); rect.offsetMax=new Vector2(-18,-10);
        weather.warningSubtitle=label.GetComponent<Text>(); weather.warningSubtitle.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        weather.warningSubtitle.fontSize=25; weather.warningSubtitle.alignment=TextAnchor.MiddleCenter;
        weather.warningSubtitle.color=Color.white; weather.warningSubtitle.raycastTarget=false;
        weather.warningSubtitle.text=weather.warning;
        weather.bonfireParticles=fire.GetComponentsInChildren<ParticleSystem>(true);
        weather.bonfireLights=fire.GetComponentsInChildren<Light>(true);
        weather.bonfireAudio=fire.GetComponentsInChildren<AudioSource>(true);
        weather.bonfireAnimators=fire.GetComponentsInChildren<Animator>(true);
        bird.gameObject.SetActive(false); panel.SetActive(false); weather.cloudField.gameObject.SetActive(false);
        EditorUtility.SetDirty(rainMat); EditorSceneManager.MarkSceneDirty(entry.gameObject.scene);
        AssetDatabase.SaveAssets(); EditorSceneManager.SaveScene(entry.gameObject.scene);
        File.WriteAllText("Temp/WeatherBuildReport.txt",$"Weather configured: delay {weather.stormDelay}s, rain {weather.rainDuration}s, clear {weather.clearingDuration}s.\nFire particles: {weather.bonfireParticles.Length}; lights: {weather.bonfireLights.Length}.\nCrossing: {weather.farBridgeEdge.position}; arrival: {entry.arrival.position}\nVoice: {weather.flyingVoice.clip}; rain audio: {weather.rainAudio.clip}\n");
    }
    static Transform Child(string name,Transform parent) { var t=new GameObject(name).transform; t.SetParent(parent,false); return t; }
    static AudioClip Clip(string name)=>AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Scene1/Audio/"+name+".wav");
    static Material SavedMaterial(string name,string shader,Color color)
    {
        string path="Assets/Scene1/Materials/"+name+".mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!material) { material=new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(material,path); }
        material.color=color; return material;
    }
}
