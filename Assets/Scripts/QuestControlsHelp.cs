using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class QuestControlsHelp : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public GameObject details;
    public Button toggle;
    public Text caption;
    readonly HashSet<int> hovering=new HashSet<int>();
    bool pinned;
    float closeAt;
    public bool IsOpen=>details.activeSelf;
    void Awake() { details.SetActive(false); toggle.onClick.AddListener(TogglePinned); }
    public void OnPointerEnter(PointerEventData data) { hovering.Add(data.pointerId); Show(true); }
    public void OnPointerExit(PointerEventData data) { hovering.Remove(data.pointerId); closeAt=Time.unscaledTime+0.35f; }
    public void TogglePinned() { pinned=!pinned; Show(pinned || hovering.Count>0); }
    void Update() { if(!pinned && hovering.Count==0 && Time.unscaledTime>closeAt) Show(false); }
    void Show(bool visible) { details.SetActive(visible); caption.text=pinned?"CONTROLS  •  PINNED":"?   CONTROLS"; }
    void OnDisable() { hovering.Clear(); pinned=false; }
}
