using UnityEngine;
using UnityEngine.XR;

public class ControllerHandVisual : MonoBehaviour
{
    public Transform controller,head;
    public bool left;
    void LateUpdate()
    {
        if(CampsiteXRInput.Tracked)
            transform.SetPositionAndRotation(controller.position,controller.rotation);
        else
            transform.SetPositionAndRotation(head.TransformPoint(new Vector3(left?-0.23f:0.23f,-0.34f,0.5f)),head.rotation);
    }
}
