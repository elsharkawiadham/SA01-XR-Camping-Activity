using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

[DefaultExecutionOrder(-500)]
public class MacXRPreview : MonoBehaviour
{
    public GameObject simulatorPrefab,observerBody;
    public CampfireWoodQuest quest;
    public Camera observer;
    public bool ThirdPerson {get;private set;}
    GameObject simulator;
    bool help=false;
    void Awake() {
#if UNITY_EDITOR_OSX
        quest.intro.entrance.player.GetComponent<NatureDesktopPreview>().enabled=false;
        simulator=Instantiate(simulatorPrefab); simulator.name="Mac XR Device Simulator (Editor only)";
        simulator.GetComponent<XRDeviceSimulator>().cameraTransform=quest.intro.entrance.player.Camera.transform;
        foreach(var canvas in simulator.GetComponentsInChildren<Canvas>(true)) canvas.gameObject.SetActive(false);
        foreach(var hand in new[]{quest.leftHand,quest.rightHand})
            foreach(var renderer in hand.GetComponent<ControllerHandVisual>().controller.GetComponentsInChildren<MeshRenderer>(true)) renderer.enabled=false;
#endif
    }
    void Update() {
#if UNITY_EDITOR_OSX
        if(Keyboard.current==null) return;
        if(Keyboard.current.f5Key.wasPressedThisFrame) SetThirdPerson(!ThirdPerson);
        if(Keyboard.current.f1Key.wasPressedThisFrame) help=!help;
#endif
    }
    public void SetThirdPerson(bool enabled) {
#if UNITY_EDITOR_OSX
        ThirdPerson=enabled; observer.enabled=enabled; observerBody.SetActive(enabled);
        quest.intro.entrance.player.Camera.enabled=!enabled;
#endif
    }
    void LateUpdate() {
        if(!ThirdPerson) return;
        var head=quest.intro.entrance.player.Camera.transform;
        var yaw=Quaternion.Euler(0,head.eulerAngles.y,0);
        observerBody.transform.SetPositionAndRotation(new Vector3(head.position.x,quest.intro.entrance.player.transform.position.y,head.position.z),yaw);
        var pivot=head.position-Vector3.up*.25f;
        var delta=yaw*new Vector3(.55f,.4f,-2.6f);
        float distance=delta.magnitude;
        foreach(var h in Physics.SphereCastAll(pivot,.14f,delta.normalized,distance,~0,QueryTriggerInteraction.Ignore))
            if(!h.transform.IsChildOf(quest.intro.entrance.player.transform)) distance=Mathf.Min(distance,Mathf.Max(.25f,h.distance-.1f));
        observer.transform.position=pivot+delta.normalized*distance; observer.transform.LookAt(pivot+yaw*Vector3.forward*.5f);
    }
    void OnGUI() {
#if UNITY_EDITOR_OSX
        if(!help) { GUI.Label(new Rect(12,10,250,25),"F1 — simulator help"); return; }
        GUILayout.BeginArea(new Rect(12,10,420,210),GUI.skin.box);
        GUILayout.Label("MAC XR PREVIEW   •   F1 hide help");
        GUILayout.Label("T / Y: left / right controller   •   Tab: cycle device");
        GUILayout.Label("WASD: joystick   •   Hold right mouse: look");
        GUILayout.Label("G: grip   •   Left mouse: trigger   •   B: A button");
        GUILayout.Label("R: rotate / move selected hand   •   P: drop backpack");
        GUILayout.Label("F5: third-person observer / first-person interactions");
        if(GUILayout.Button("Drop backpack from shoulder")) quest.backpack.GetComponent<ShoulderBackpack>().Drop();
        if(GUILayout.Button(ThirdPerson?"Return to first person":"Third-person observer")) SetThirdPerson(!ThirdPerson);
        if(ThirdPerson) GUILayout.Label(quest.instruction.text);
        GUILayout.EndArea();
#endif
    }
    void OnDestroy() { if(simulator) Destroy(simulator); }
}
