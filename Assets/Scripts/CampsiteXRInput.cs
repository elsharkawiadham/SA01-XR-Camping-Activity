using UnityEngine;
using UnityEngine.InputSystem.XR;
using UnityEngine.InputSystem.Controls;
using UnityEngine.XR;
public static class CampsiteXRInput
{
    public static bool Tracked => UnityEngine.InputSystem.InputSystem.GetDevice<XRHMD>() != null || XRSettings.isDeviceActive || InputDevices.GetDeviceAtXRNode(XRNode.Head).isValid;
    public static float Grip(bool left) => Value(left,"grip");
    public static float Value(bool left,string control) => (left?XRController.leftHand:XRController.rightHand)?.TryGetChildControl<AxisControl>(control)?.ReadValue() ?? 0;
    public static bool Pressed(bool left,string control) => (left?XRController.leftHand:XRController.rightHand)?.TryGetChildControl<ButtonControl>(control)?.isPressed ?? false;
}
