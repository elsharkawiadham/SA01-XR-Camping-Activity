using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

public static class QuestGuideUIBuilder
{
    static readonly Color Ink=new Color(0.025f,0.065f,0.062f,0.97f);
    static readonly Color Mint=new Color(0.65f,0.91f,0.77f);
    [MenuItem("Tools/Nature Project/Repair Guide Panel Renderers")]
    static void RepairPanels()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) return;
        var guide=Object.FindAnyObjectByType<ParrotGuidePresentation>(); if(!guide) return;
        foreach(var panel in guide.GetComponentsInChildren<GuideRoundedPanel>(true))
            if(!panel.GetComponent<CanvasRenderer>()) panel.gameObject.AddComponent<CanvasRenderer>();
        EditorSceneManager.MarkSceneDirty(guide.gameObject.scene); EditorSceneManager.SaveScene(guide.gameObject.scene);
    }
    [MenuItem("Tools/Nature Project/Build Quest Guide UI")]
    public static void Build()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || Object.FindAnyObjectByType<ParrotGuidePresentation>()) return;
        var e=Object.FindAnyObjectByType<BridgeEntranceSequence>(); var w=Object.FindAnyObjectByType<BridgeWeatherSequence>();
        if(!e || !w) return;
        Directory.CreateDirectory("Backups"); File.Copy(e.gameObject.scene.path,"Backups/BeforeGuideUI-"+System.DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity");
        var camera=e.player.Camera;
        var root=new GameObject("Quest Guide Presentation"); root.transform.SetParent(camera.transform,false);
        Undo.RegisterCreatedObjectUndo(root,"Build Quest Guide UI");
        var guide=root.AddComponent<ParrotGuidePresentation>(); guide.entrance=e; guide.weather=w;
        e.subtitle.transform.parent.gameObject.SetActive(false);
        w.warningSubtitle.transform.parent.gameObject.SetActive(false);
        var card=Canvas("Parrot Dialogue Card",root.transform,camera,new Vector3(0,-0.48f,2.3f),new Vector2(1000,230),0.0017f);
        guide.card=card.gameObject.AddComponent<CanvasGroup>(); guide.card.blocksRaycasts=false;
        Panel("Soft border",card.transform,Vector2.zero,new Vector2(1006,236),new Color(0.4f,0.7f,0.58f,0.7f));
        Panel("Deep forest card",card.transform,Vector2.zero,new Vector2(1000,230),Ink);
        guide.speaker=Label("Speaker",card.transform,"YOUR GUIDE  /  WELCOME TO THE CAMPSITE",new Vector2(0,76),new Vector2(920,34),26,Mint);
        guide.caption=Label("Spoken words",card.transform,"Welcome to this public space!",new Vector2(0,-1),new Vector2(910,112),48,new Color(1,0.985f,0.94f));
        var track=new GameObject("Speech progress",typeof(RectTransform),typeof(Image)); track.transform.SetParent(card.transform,false);
        var trackRect=track.GetComponent<RectTransform>(); trackRect.sizeDelta=new Vector2(900,4); trackRect.anchoredPosition=new Vector2(0,-91);
        guide.progress=track.GetComponent<Image>(); guide.progress.color=Mint; guide.progress.raycastTarget=false;
        guide.progress.type=Image.Type.Filled; guide.progress.fillMethod=Image.FillMethod.Horizontal;
        // Filled Images need a sprite; a built-in white sprite gives a crisp progress line.
        guide.progress.sprite=AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        e.subtitle=guide.caption; w.warningSubtitle=guide.caption;

        var bird=Object.Instantiate(w.flyingParrot.gameObject,root.transform).transform;
        bird.name="Welcome Flying Parrot";
        foreach(var renderer in bird.GetComponentsInChildren<MeshRenderer>(true).Concat(w.flyingParrot.GetComponentsInChildren<MeshRenderer>(true)))
        {
            var source=renderer.sharedMaterial;
            string path="Assets/Scene1/Materials/Guide UI "+source.name+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!material)
            { material=new Material(Shader.Find("Universal Render Pipeline/Unlit")); material.color=source.color; AssetDatabase.CreateAsset(material,path); }
            renderer.sharedMaterial=material;
        }
        foreach(var audio in bird.GetComponentsInChildren<AudioSource>(true)) Object.DestroyImmediate(audio);
        bird.localRotation=Quaternion.Euler(0,180,0);
        var renderers=bird.GetComponentsInChildren<Renderer>(true); var b=renderers[0].bounds;
        foreach(var r in renderers) b.Encapsulate(r.bounds);
        bird.position+=camera.transform.TransformPoint(new Vector3(0.8f,0.23f,2.1f))-b.center;
        guide.welcomeBird=bird; guide.leftWing=bird.Find("Left wing"); guide.rightWing=bird.Find("Right wing");
        guide.beak=bird.GetComponentsInChildren<Transform>(true).First(t=>t.name=="Animated lower beak");
        var voiceObject=new GameObject("Flying Welcome Voice"); voiceObject.transform.SetParent(root.transform,false);
        voiceObject.transform.localPosition=new Vector3(0.8f,0.23f,2.1f);
        var voice=voiceObject.AddComponent<AudioSource>(); EditorUtility.CopySerialized(e.parrotVoice,voice);
        voice.playOnAwake=false; voice.spatialBlend=0.35f; voice.minDistance=2;
        e.parrotVoice.enabled=false; e.parrotVoice=voice;
        e.parrotHead.parent.parent.gameObject.SetActive(false);
        bird.gameObject.SetActive(false);
        foreach(var text in e.GetComponentsInChildren<Text>(true))
            if(text.name=="Instructions") text.text="Explore freely, or point at an option\nand squeeze the trigger to select.";

        var helpCanvas=Canvas("Quest Controller Help",root.transform,camera,new Vector3(0.95f,0.77f,2.5f),new Vector2(660,600),0.00165f);
        helpCanvas.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
        helpCanvas.gameObject.AddComponent<GraphicRaycaster>();
        var help=helpCanvas.gameObject.AddComponent<QuestControlsHelp>();
        var pill=Panel("Controls button",helpCanvas.transform,Vector2.zero,new Vector2(310,78),Ink); pill.raycastTarget=true;
        help.toggle=pill.gameObject.AddComponent<Button>(); help.toggle.targetGraphic=pill;
        var colours=help.toggle.colors; colours.highlightedColor=new Color(0.65f,1,0.8f); help.toggle.colors=colours;
        help.caption=Label("Controls label",pill.transform,"?   CONTROLS",Vector2.zero,new Vector2(285,55),32,Mint);
        var details=new GameObject("Controller Instructions",typeof(RectTransform)); details.transform.SetParent(helpCanvas.transform,false);
        details.GetComponent<RectTransform>().anchoredPosition=new Vector2(-125,-294);
        help.details=details;
        Panel("Help border",details.transform,Vector2.zero,new Vector2(654,484),Mint);
        var body=Panel("Help card",details.transform,Vector2.zero,new Vector2(648,478),Ink); body.raycastTarget=true;
        Label("Help title",details.transform,"MOVE AT YOUR OWN PACE",new Vector2(0,190),new Vector2(580,40),30,Mint);
        Label("Controller actions",details.transform,
            "<b>LEFT STICK</b>   Walk in any direction\n\n<b>RIGHT STICK</b>   Left / right to turn\n\n<b>TELEPORT</b>   Right stick forward,\naim at the ground, then release\n\n<b>A BUTTON</b>   Jump\n\n<b>TRIGGER</b>   Select signs and buttons",
            new Vector2(0,-6),new Vector2(582,337),28,Color.white,TextAnchor.UpperLeft);
        Label("Help hint",details.transform,"Point away to close • Select Controls to pin",new Vector2(0,-210),new Vector2(592,32),23,Mint);
        details.SetActive(false);
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(e.gameObject.scene); EditorSceneManager.SaveScene(e.gameObject.scene);
        File.WriteAllText("Temp/QuestGuideUIBuild.txt","Created shared 48pt dialogue card, camera-right welcome parrot, and XR-ray hover help. Removed visible desktop instructions.\n");
    }
    static Canvas Canvas(string name,Transform parent,Camera camera,Vector3 position,Vector2 size,float scale)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Canvas)); go.transform.SetParent(parent,false);
        go.transform.localPosition=position; go.transform.localScale=Vector3.one*scale;
        go.GetComponent<RectTransform>().sizeDelta=size;
        var c=go.GetComponent<Canvas>(); c.renderMode=RenderMode.WorldSpace; c.worldCamera=camera; c.sortingOrder=40;
        return c;
    }
    static GuideRoundedPanel Panel(string name,Transform parent,Vector2 pos,Vector2 size,Color color)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(CanvasRenderer),typeof(GuideRoundedPanel)); go.transform.SetParent(parent,false);
        var rect=go.GetComponent<RectTransform>(); rect.anchoredPosition=pos; rect.sizeDelta=size;
        var panel=go.GetComponent<GuideRoundedPanel>(); panel.color=color; panel.raycastTarget=false; return panel;
    }
    static Text Label(string name,Transform parent,string content,Vector2 pos,Vector2 size,int fontSize,Color color,TextAnchor alignment=TextAnchor.MiddleCenter)
    {
        var go=new GameObject(name,typeof(RectTransform),typeof(Text)); go.transform.SetParent(parent,false);
        var rect=go.GetComponent<RectTransform>(); rect.anchoredPosition=pos; rect.sizeDelta=size;
        var text=go.GetComponent<Text>(); text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize=fontSize;
        text.text=content; text.color=color; text.alignment=alignment; text.raycastTarget=false;
        return text;
    }
}
