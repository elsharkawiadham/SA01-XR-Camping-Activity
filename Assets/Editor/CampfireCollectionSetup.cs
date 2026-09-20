using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public static class CampfireCollectionSetup
{
    [MenuItem("Tools/Nature Project/Build Wood Collection And Hands")]
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) return;
        if(Object.FindAnyObjectByType<CampfireWoodQuest>()) { Finish(); return; }
        var intro=Object.FindAnyObjectByType<BonfireStorySequence>(); if(!intro) return;
        var e=intro.entrance; var rig=e.player; var camera=rig.Camera;
        var backpack=Object.FindObjectsByType<Transform>().First(t=>t.name=="Backpack");
        var audio=AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Scene1/Audio/ParrotWoodCollected.wav"); if(!audio) return;
        Directory.CreateDirectory("Backups"); File.Copy(e.gameObject.scene.path,"Backups/BeforeWoodCollection-"+System.DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity");
        var root=new GameObject("Scene 03 | Collect Wood and Relight"); root.transform.SetParent(intro.transform.parent,true);
        var q=root.AddComponent<CampfireWoodQuest>(); q.intro=intro; q.fire=intro.campfire; q.backpack=backpack; q.collectedSpeech=audio;
        var guide=Object.FindAnyObjectByType<ParrotGuidePresentation>(); guide.woodCollectedPrompt=audio;
        var glove=Mat("Forest Gloves",new Color(0.13f,0.23f,0.18f)); var trim=Mat("Glove Palms",new Color(0.53f,0.42f,0.25f));
        q.leftHand=Hand(rig.transform,camera.transform,true,glove,trim); q.rightHand=Hand(rig.transform,camera.transform,false,glove,trim);
        q.stack=new GameObject("Carried Wood Stack").transform; q.stack.SetParent(q.leftHand,false); q.stack.localPosition=new Vector3(0,0.065f,0.08f);
        var bark=Mat("Collectible Bark",new Color(0.24f,0.10f,0.035f)); var cut=Mat("Cut Wood",new Color(0.74f,0.49f,0.22f));
        var mint=Mat("Pickup Marker",new Color(0.45f,0.9f,0.65f));
        var offsets=new[]{new Vector3(-1.6f,0,-1.1f),new Vector3(0.1f,0,-2.0f),new Vector3(1.7f,0,-0.8f)};
        q.wood=new Transform[3];
        for(int i=0;i<3;i++)
        {
            var piece=new GameObject("Firewood Pickup "+(i+1)).transform; piece.SetParent(root.transform,false);
            var position=intro.campfire.position+offsets[i];
            var hits=Physics.RaycastAll(position+Vector3.up*4,Vector3.down,10,~0,QueryTriggerInteraction.Ignore);
            var ground=hits.Where(h=>h.normal.y>0.5f && !h.transform.IsChildOf(rig.transform)).OrderBy(h=>h.distance).FirstOrDefault();
            if(ground.collider) position.y=ground.point.y;
            piece.position=position+Vector3.up*0.055f;
            Primitive("Wood piece",piece,PrimitiveType.Cylinder,Vector3.zero,new Vector3(0.08f,0.22f,0.08f),bark).localRotation=Quaternion.Euler(0,0,90);
            foreach(float end in new[]{-0.222f,0.222f}) Primitive("Cut end",piece,PrimitiveType.Cylinder,new Vector3(end,0,0),new Vector3(0.079f,0.002f,0.079f),cut).localRotation=Quaternion.Euler(0,0,90);
            var box=piece.gameObject.AddComponent<BoxCollider>(); box.size=new Vector3(0.48f,0.10f,0.10f);
            Item(piece.gameObject,q,CampfireQuestItem.Kind.Wood,i); q.wood[i]=piece;
            // Small physical marker helps identify the three quest pieces without covering the environment.
            Primitive("Grip marker",piece,PrimitiveType.Cube,new Vector3(0,0.045f,0),new Vector3(0.035f,0.005f,0.08f),mint);
        }
        Item(backpack.gameObject,q,CampfireQuestItem.Kind.Backpack);
        var fireItem=new GameObject("Bonfire Wood Placement Target"); fireItem.transform.SetParent(intro.campfire,false);
        fireItem.transform.position=intro.campfire.position+Vector3.up*0.25f;
        fireItem.transform.localScale=new Vector3(1/intro.campfire.lossyScale.x,1/intro.campfire.lossyScale.y,1/intro.campfire.lossyScale.z);
        var fireCollider=fireItem.AddComponent<BoxCollider>(); fireCollider.size=new Vector3(0.9f,0.6f,0.9f); fireCollider.isTrigger=false;
        Item(fireItem,q,CampfireQuestItem.Kind.Bonfire);
        q.backpackContents=new GameObject("Backpack Contents | Lighter"); q.backpackContents.transform.SetParent(root.transform,true);
        var bagBounds=backpack.GetComponentInChildren<Renderer>().bounds;
        q.backpackContents.transform.position=new Vector3(bagBounds.center.x,bagBounds.max.y+0.07f,bagBounds.center.z);
        var tool=new GameObject("Camping Lighter").transform; tool.SetParent(q.backpackContents.transform,false); q.tool=tool;
        var red=Mat("Lighter Orange",new Color(0.95f,0.27f,0.055f)); var metal=Mat("Lighter Metal",new Color(0.55f,0.58f,0.6f));
        Primitive("Lighter body",tool,PrimitiveType.Cube,Vector3.zero,new Vector3(0.04f,0.09f,0.025f),red);
        Primitive("Metal top",tool,PrimitiveType.Cube,new Vector3(0,0.055f,0),new Vector3(0.04f,0.02f,0.025f),metal);
        var toolCollider=tool.gameObject.AddComponent<BoxCollider>(); toolCollider.size=new Vector3(0.07f,0.15f,0.055f);
        Item(tool.gameObject,q,CampfireQuestItem.Kind.Lighter);
        q.backpackContents.SetActive(false);
        var hud=new GameObject("Wood Collection | Top Left",typeof(RectTransform),typeof(Canvas)); hud.transform.SetParent(camera.transform,false);
        hud.transform.localPosition=new Vector3(-0.95f,0.72f,2.5f); hud.transform.localScale=Vector3.one*0.0019f;
        hud.GetComponent<RectTransform>().sizeDelta=new Vector2(570,170);
        var canvas=hud.GetComponent<Canvas>(); canvas.renderMode=RenderMode.WorldSpace; canvas.worldCamera=camera; canvas.overrideSorting=true; canvas.sortingOrder=1100;
        var background=hud.AddComponent<GuideRoundedPanel>(); background.color=new Color(0.025f,0.065f,0.06f,0.96f); background.raycastTarget=false;
        q.counter=Text("Remaining Pieces",hud.transform,new Vector2(0,48),new Vector2(530,45),38);
        q.instruction=Text("Next action",hud.transform,new Vector2(0,-25),new Vector2(530,95),27);
        q.hud=hud;
        var overlay=AssetDatabase.LoadAssetAtPath<Material>("Assets/Scene1/Materials/Guide Always Visible.mat");
        foreach(var graphic in hud.GetComponentsInChildren<Graphic>()) { graphic.material=overlay; graphic.raycastTarget=false; }
        var steps=rig.GetComponent<SurfaceFootsteps>(); steps.grass=Enumerable.Range(1,3).Select(i=>AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Scene1/Audio/GrassStep{i}.wav")).ToArray();
        steps.wood=Enumerable.Range(1,3).Select(i=>AssetDatabase.LoadAssetAtPath<AudioClip>($"Assets/Scene1/Audio/WoodStep{i}.wav")).ToArray();
        if(!steps.source) steps.source=rig.gameObject.AddComponent<AudioSource>();
        steps.source.enabled=true; steps.source.gameObject.SetActive(true); steps.source.volume=0.8f; steps.source.spatialBlend=0; steps.source.mute=false; steps.source.playOnAwake=false; steps.stride=0.65f;
        EditorUtility.SetDirty(steps); EditorUtility.SetDirty(steps.source); EditorUtility.SetDirty(guide);
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(e.gameObject.scene); EditorSceneManager.SaveScene(e.gameObject.scene);
        File.WriteAllText("Temp/WoodCollectionSetup.txt",$"Three marked pickup pieces, two controller-driven gloves, counter, backpack lighter and relighting configured.\nFootstep clips: grass {steps.grass.Count(c=>c)}, wood {steps.wood.Count(c=>c)}. Source volume {steps.source.volume}; stride {steps.stride}.\n");
    }
    static void Finish()
    {
        var q=Object.FindAnyObjectByType<CampfireWoodQuest>();
        var steps=q.intro.entrance.player.GetComponent<SurfaceFootsteps>();
        if(!steps.source) steps.source=steps.gameObject.AddComponent<AudioSource>();
        steps.source.enabled=true; steps.source.volume=0.8f; steps.source.spatialBlend=0; steps.source.mute=false; steps.source.playOnAwake=false; steps.stride=0.65f;
        EditorUtility.SetDirty(steps); EditorSceneManager.MarkSceneDirty(q.gameObject.scene); EditorSceneManager.SaveScene(q.gameObject.scene); AssetDatabase.SaveAssets();
        File.WriteAllText("Temp/WoodCollectionSetup.txt",$"Collection scene saved; grass clips {steps.grass.Count(c=>c)}, wood clips {steps.wood.Count(c=>c)}, audio source restored.\n");
    }
    static Transform Hand(Transform rig,Transform head,bool left,Material glove,Material trim)
    {
        var hand=new GameObject(left?"Left Controller Hand | Carry":"Right Controller Hand | Interact").transform; hand.SetParent(rig,false);
        var pose=hand.gameObject.AddComponent<ControllerHandVisual>(); pose.head=head; pose.left=left;
        pose.controller=rig.GetComponentsInChildren<Transform>(true).First(t=>t.name==(left?"Left Controller":"Right Controller"));
        Primitive("Palm",hand,PrimitiveType.Cube,Vector3.zero,new Vector3(0.085f,0.035f,0.095f),glove);
        Primitive("Palm grip",hand,PrimitiveType.Cube,new Vector3(0,0.022f,0.012f),new Vector3(0.07f,0.01f,0.07f),trim);
        for(int f=0;f<4;f++) Primitive("Finger "+f,hand,PrimitiveType.Capsule,new Vector3(-0.031f+f*0.02f,0.013f,0.065f),new Vector3(0.017f,0.035f,0.017f),glove).localRotation=Quaternion.Euler(65,0,0);
        Primitive("Thumb",hand,PrimitiveType.Capsule,new Vector3(left?0.052f:-0.052f,0.015f,0.016f),new Vector3(0.021f,0.032f,0.021f),glove).localRotation=Quaternion.Euler(40,0,left?-30:30);
        return hand;
    }
    static void Item(GameObject go,CampfireWoodQuest quest,CampfireQuestItem.Kind kind,int index=0)
    {
        if(!go.GetComponentInChildren<Collider>()) go.AddComponent<BoxCollider>();
        var interaction=go.GetComponent<XRSimpleInteractable>()??go.AddComponent<XRSimpleInteractable>();
        interaction.colliders.Clear(); interaction.colliders.AddRange(go.GetComponentsInChildren<Collider>());
        var item=go.AddComponent<CampfireQuestItem>(); item.quest=quest; item.kind=kind; item.index=index;
    }
    static Material Mat(string name,Color color)
    {
        string path="Assets/Scene1/Materials/"+name+".mat"; var m=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(!m) { m=new Material(Shader.Find("Universal Render Pipeline/Lit")); m.color=color; AssetDatabase.CreateAsset(m,path); } return m;
    }
    static Transform Primitive(string name,Transform parent,PrimitiveType type,Vector3 pos,Vector3 size,Material material)
    {
        var go=GameObject.CreatePrimitive(type); go.name=name; Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent,false); go.transform.localPosition=pos; go.transform.localScale=size; go.GetComponent<Renderer>().sharedMaterial=material; return go.transform;
    }
    static Text Text(string name,Transform parent,Vector2 pos,Vector2 size,int font)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Text)); go.transform.SetParent(parent,false);
        var r=go.GetComponent<RectTransform>(); r.anchoredPosition=pos; r.sizeDelta=size;
        var text=go.GetComponent<Text>(); text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize=font; text.color=Color.white; text.alignment=TextAnchor.MiddleCenter; return text;
    }
}
