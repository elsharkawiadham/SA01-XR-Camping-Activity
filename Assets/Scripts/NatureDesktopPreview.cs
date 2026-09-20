using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR;
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using System.Collections.Generic;

/// <summary>Keyboard walking for scene checks without a headset. Never drives a tracked headset.</summary>
public class NatureDesktopPreview : MonoBehaviour
{
    public bool MovementAllowed { get; set; } = true;
    [SerializeField] float walkSpeed = 2.2f;
    [SerializeField] float mouseSensitivity = 0.12f;
    [SerializeField] float jumpHeight = 1.25f;
    XROrigin origin;
    CharacterController body;
    bool configured;
    float pitch;
    float verticalSpeed;
    readonly List<Behaviour> pausedXRBehaviours = new List<Behaviour>();

    void Start()
    {
        origin = GetComponent<XROrigin>();
        body = GetComponent<CharacterController>();
    }

    void Update()
    {
        // Leave the XR rig entirely in control when a real or simulated HMD is connected.
        if (CampsiteXRInput.Tracked)
        {
            if (configured)
            {
                foreach (var behaviour in pausedXRBehaviours) if (behaviour) behaviour.enabled = true;
                Cursor.lockState = CursorLockMode.None;
                enabled = false;
            }
            return;
        }
        if (!configured)
        {
            foreach (var provider in GetComponentsInChildren<LocomotionProvider>(true)) Pause(provider);
            foreach (var driver in GetComponentsInChildren<TrackedPoseDriver>(true)) Pause(driver);
            origin.CameraFloorOffsetObject.transform.localPosition = Vector3.up * 1.70f;
            origin.Camera.transform.localPosition = Vector3.zero;
            origin.Camera.transform.localRotation = Quaternion.identity;
            body.height = 1.80f;
            body.center = Vector3.up * 0.90f;
            body.radius = 0.28f;
            body.skinWidth = 0.03f;
            body.stepOffset = 0.25f;
            configured = true;
        }
        var keyboard = Keyboard.current;
        var mouse = Mouse.current;
        if (keyboard == null || !Application.isFocused) return;
        bool looking = mouse != null && mouse.rightButton.isPressed;
        Cursor.lockState = looking ? CursorLockMode.Locked : CursorLockMode.None;
        if (looking)
        {
            var delta = mouse.delta.ReadValue() * mouseSensitivity;
            transform.Rotate(0, delta.x, 0);
            pitch = Mathf.Clamp(pitch - delta.y, -75, 75);
            origin.Camera.transform.localRotation = Quaternion.Euler(pitch, 0, 0);
        }
        var move = new Vector2((keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0),
            (keyboard.wKey.isPressed ? 1 : 0) - (keyboard.sKey.isPressed ? 1 : 0));
        move = Vector2.ClampMagnitude(move, 1);
        if (!MovementAllowed) move = Vector2.zero;
        if (body.isGrounded && verticalSpeed < 0) verticalSpeed = -2;
        if (MovementAllowed && body.isGrounded && keyboard.spaceKey.wasPressedThisFrame)
            verticalSpeed = Mathf.Sqrt(2f * Mathf.Abs(Physics.gravity.y) * jumpHeight);
        verticalSpeed += Physics.gravity.y * Time.deltaTime;
        body.Move((transform.forward * move.y * walkSpeed + transform.right * move.x * walkSpeed
            + Vector3.up * verticalSpeed) * Time.deltaTime);
    }

    void OnDisable() { Cursor.lockState = CursorLockMode.None; }
    void Pause(Behaviour behaviour)
    {
        if (!behaviour.enabled) return;
        pausedXRBehaviours.Add(behaviour);
        behaviour.enabled = false;
    }
}
