using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class BonfireStorySetup
{
    [MenuItem("Tools/Nature Project/Set Small Bonfire And Scene Three")]
    static void Apply()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) return;
        var e=Object.FindAnyObjectByType<BridgeEntranceSequence>(); var w=Object.FindAnyObjectByType<BridgeWeatherSequence>();
        var g=Object.FindAnyObjectByType<ParrotGuidePresentation>(); if(!e || !w || !g) return;
        var fire=Object.FindObjectsByType<Transform>().First(t=>t.name=="Campfire Lit");
        var clip=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Scene1/Audio/ParrotFirewoodRequest.wav");
        if(!clip) { Debug.LogError("Firewood dialogue audio not imported."); return; }
        Directory.CreateDirectory("Backups"); File.Copy(e.gameObject.scene.path,"Backups/BeforeSmallBonfire-"+System.DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity");
        var meshes=fire.GetComponentsInChildren<MeshRenderer>();
        var bounds=meshes[0].bounds; foreach(var mesh in meshes) bounds.Encapsulate(mesh.bounds);
        var centre=new Vector3(bounds.center.x,bounds.max.y+0.015f,bounds.center.z);
        var report=new StringBuilder("Small bonfire setup\n");
        foreach(var p in w.bonfireParticles.OrderBy(p=>Depth(p.transform)))
        {
            report.AppendLine($"Before {p.name}: size={p.main.startSize.constantMax}, rate={p.emission.rateOverTime.constantMax}, scale={p.transform.lossyScale}");
            Undo.RecordObject(p,"Reduce fire particles"); Undo.RecordObject(p.transform,"Normalize effect scale");
            p.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            var parentScale=p.transform.parent.lossyScale;
            p.transform.localScale=new Vector3(1/parentScale.x,1/parentScale.y,1/parentScale.z);
            p.transform.SetPositionAndRotation(centre,Quaternion.identity);
            bool spark=p.name.ToLowerInvariant().Contains("spark");
            var main=p.main; main.scalingMode=ParticleSystemScalingMode.Shape; main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.startSize3D=false; main.startSize=new ParticleSystem.MinMaxCurve(spark?0.012f:0.08f,spark?0.025f:0.16f);
            main.startSpeed=new ParticleSystem.MinMaxCurve(0.35f,spark?0.7f:0.55f);
            main.startLifetime=new ParticleSystem.MinMaxCurve(0.45f,spark?1:0.8f);
            main.maxParticles=spark?6:24; main.gravityModifier=0; main.loop=true; main.playOnAwake=true;
            var emission=p.emission; emission.enabled=true; emission.rateOverTime=spark?2:14; emission.rateOverDistance=0; emission.SetBursts(new ParticleSystem.Burst[0]);
            var shape=p.shape; shape.enabled=true; shape.shapeType=ParticleSystemShapeType.Cone; shape.angle=8; shape.radius=spark?0.1f:0.18f;
            shape.position=Vector3.zero; shape.scale=Vector3.one; shape.rotation=new Vector3(-90,0,0);
            var velocity=p.velocityOverLifetime; velocity.enabled=false; var force=p.forceOverLifetime; force.enabled=false;
            var noise=p.noise; noise.enabled=false; var sub=p.subEmitters; sub.enabled=false;
            var size=p.sizeOverLifetime; size.enabled=true; size.size=new ParticleSystem.MinMaxCurve(1,AnimationCurve.EaseInOut(0,1,1,0));
            var speedSize=p.sizeBySpeed; speedSize.enabled=false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(p); PrefabUtility.RecordPrefabInstancePropertyModifications(p.transform);
            report.AppendLine($"After {p.name}: size={main.startSize.constantMin}-{main.startSize.constantMax}m, rate={emission.rateOverTime.constant}, cap={main.maxParticles}");
        }
        foreach(var animator in w.bonfireAnimators) { Undo.RecordObject(animator,"Keep fire light modest"); animator.enabled=false; PrefabUtility.RecordPrefabInstancePropertyModifications(animator); }
        foreach(var light in w.bonfireLights)
        { Undo.RecordObject(light,"Reduce fire glow"); light.intensity=1.2f; light.range=2.5f; light.shadows=LightShadows.None; PrefabUtility.RecordPrefabInstancePropertyModifications(light); }
        var scene3=fire.GetComponent<BonfireStorySequence>()??fire.gameObject.AddComponent<BonfireStorySequence>();
        scene3.entrance=e; scene3.weather=w; scene3.campfire=fire; scene3.firewoodPrompt=clip; scene3.approachDistance=2.5f;
        g.firewoodPrompt=clip; EditorUtility.SetDirty(g); EditorUtility.SetDirty(scene3);
        EditorSceneManager.MarkSceneDirty(e.gameObject.scene); EditorSceneManager.SaveScene(e.gameObject.scene);
        report.AppendLine("Scene 3: one-time, within 2.5m, only after rain clears. Audio: "+AssetDatabase.GetAssetPath(clip));
        File.WriteAllText("Temp/BonfireSetup.txt",report.ToString());
    }
    static int Depth(Transform t) { int n=0; while(t.parent) {n++;t=t.parent;} return n; }
}
