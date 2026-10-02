using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

[RequireComponent(typeof(XRSimpleInteractable))]
public class CampfireQuestItem : MonoBehaviour
{
    public enum Kind { Wood, Backpack, Lighter, Bonfire, Axe, FuelWood, Tent, Lantern, ChopTarget }
    public Kind kind;
    public CampfireWoodQuest quest;
    public int index;
    XRSimpleInteractable interaction;
    void Awake() { interaction=GetComponent<XRSimpleInteractable>(); interaction.selectEntered.AddListener(Selected); }
    void Selected(SelectEnterEventArgs args)
    {
        if(args.interactorObject==null) quest.Request(this);
        else quest.Request(this,quest.SelectingLeft(args.interactorObject.transform));
    }
    void OnDestroy() { if(interaction) interaction.selectEntered.RemoveListener(Selected); }
}
