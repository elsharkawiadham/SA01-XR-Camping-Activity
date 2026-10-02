using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.XR.CoreUtils;

[DefaultExecutionOrder(-50)]
public class CampsiteCrouch : MonoBehaviour
{
    public float crouchedHeight=.85f;
    public bool IsCrouched {get;private set;}
    XROrigin rig;
    CharacterController body;
    Transform space;
    bool pressedBefore;
    void Awake()
    {
        rig=GetComponent<XROrigin>(); body=GetComponent<CharacterController>();
        var floor=rig.CameraFloorOffsetObject.transform;
        var children=new List<Transform>(); foreach(Transform child in floor) children.Add(child);
        space=new GameObject("Controller Crouch Offset").transform; space.SetParent(floor,false);
        foreach(var child in children) child.SetParent(space,true);
    }
    public bool SetCrouched(bool crouched)
    {
        if(!crouched && IsCrouched)
        {
            float height=rig.CameraInOriginSpaceHeight-space.localPosition.y;
            var ground=rig.CameraInOriginSpacePos; ground.y=0;
            var bottom=transform.TransformPoint(ground+Vector3.up*(body.radius+.06f));
            var top=transform.TransformPoint(ground+Vector3.up*Mathf.Max(body.radius,height-body.radius));
            foreach(var c in Physics.OverlapCapsule(bottom,top,body.radius*.95f,~0,QueryTriggerInteraction.Ignore))
                if(!c.transform.IsChildOf(transform)) return false;
        }
        IsCrouched=crouched; return true;
    }
    void Update()
    {
        bool pressed=CampsiteXRInput.Value(false,"secondaryButton")>.5f;
        if((pressed && !pressedBefore) || (Keyboard.current!=null && Keyboard.current.cKey.wasPressedThisFrame)) SetCrouched(!IsCrouched);
        pressedBefore=pressed;
        UpdateHeight(Time.deltaTime);
    }
    public void UpdateHeight(float deltaTime)
    {
        float trackedHeight=rig.CameraInOriginSpaceHeight-space.localPosition.y;
        float target=IsCrouched ? -Mathf.Max(0,trackedHeight-crouchedHeight) : 0;
        space.localPosition=Vector3.up*Mathf.MoveTowards(space.localPosition.y,target,deltaTime*2.5f);
        float height=Mathf.Max(body.radius*2,rig.CameraInOriginSpaceHeight);
        body.height=height;
        var camera=rig.CameraInOriginSpacePos; body.center=new Vector3(camera.x,height*.5f,camera.z);
    }
}
