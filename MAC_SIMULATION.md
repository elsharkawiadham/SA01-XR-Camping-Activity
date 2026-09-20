# Mac simulation

Open `Assets/NightParkDigitalTwin.unity`, press Play and click the Game view. The XR Device Simulator starts in the Editor only. No Quest connection is required. This tests XR input and interaction logic, not Quest graphics performance or comfort.

- T selects the left controller; Y selects the right controller. Tab cycles devices.
- WASD drives the selected controller's joystick. Select the left controller for walking; the right joystick controls turning/teleporting according to the rig's bindings.
- Hold the right mouse button and move the mouse to look around.
- G holds grip to select an object. Left mouse holds trigger. B represents the selected controller's primary button (A on the right controller).
- R switches mouse manipulation between moving and rotating the selected hand. 1 selects joystick input; 3 selects device-position input. Position mode can move through scenery because it simulates physical tracking; use joystick mode for collision tests.
- P drops the backpack from the shoulder onto nearby ground. It stays hidden until dropped and cannot be searched until the wood has been delivered. Select the dropped bag, then its lighter. Hold the lighter near the fire and press the right trigger.
- F1 shows/hides the compact Mac help panel. It starts collapsed, and the duplicate standard simulator overlay is hidden.
- F5 toggles an optional third-person observer. Return to first person for accurate aiming and interaction tests. The observer has a placeholder body, not a finished animated third-person character.

Hands use the project's Unity XR Hands skinned human meshes with procedural grip curl and forearm/sleeve motion. They are controller-driven, not optical hand tracking. Existing primitive gloves are retained inactive for recovery. Full anatomical arm IK and authored character animations remain polish work.

The simulator is instantiated only under `UNITY_EDITOR`. Headset configuration and device acceptance testing remain separate work. Scene backups are in `Backups/BeforeMacSimulator-*.unity`.
