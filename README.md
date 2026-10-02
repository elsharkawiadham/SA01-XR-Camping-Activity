# Campsite — XR Individual Assignment

A guided VR campsite experience for **Meta Quest 3 connected to a Windows PC through Quest Link**. Explore the park, cross the bridge, experience a rain shower, and restore the campfire with help from a parrot guide.

**The game scene is [`Assets/NightParkDigitalTwin.unity`](Assets/NightParkDigitalTwin.unity).** This repository is one Unity project, containing the modified game. Imported asset/sample folders support the project; their demo scenes are not the game and are excluded from the game's build.

## Choose your download

| Goal | What you need |
| --- | --- |
| Play without Unity | A `Campsite-Windows-….zip` executable package from [Releases](https://github.com/elsharkawiadham/SA01-XR-Camping-Activity/releases), when published |
| Inspect, edit, or run in Unity | This repository: **Code → Download ZIP**, or clone it |

**No tested Windows executable is supplied by this change.** Until one is built, tested, and uploaded to Releases, use the Unity instructions below. GitHub's automatically generated **Source code (zip)** is not a playable Windows build.

## Set up Quest Link on Windows

You need a Link-compatible Windows gaming PC, a Quest 3 with Touch controllers, and a compatible USB Link cable. See Meta's [current PC requirements](https://developers.meta.com/vr/documentation/unity/unity-link/) before testing.

1. Install the Meta Link PC app (called Meta Quest Link or Meta Horizon Link depending on version), and complete headset device setup.
2. Connect the Quest 3 using the Link cable. Check that the PC app recognizes it; use its cable connection test if needed.
3. In the PC app, open **Settings → General → OpenXR Runtime** and set Meta Link as the active runtime.
4. Put on the headset, enable **Quest Link** in Settings, and launch it. Keep the PC app running.
5. Start the game or Unity Play mode only after Link is connected. Restart Unity if it was already running before changing the runtime.

This is a **Windows PC VR** workflow, not an Android APK installation. macOS can be used for editing but cannot run Quest Link. See [Meta's official Link setup and runtime guide](https://developers.meta.com/vr/documentation/unity/unity-link/).

## How to play

1. Follow the welcome guide and explore the campsite.
2. Cross the bridge. A brief shower extinguishes the bonfire.
3. Approach the bonfire and follow the parrot's request to collect wood.
4. Pick up wood; your backpack drops to the ground. Bring all **three** pieces to the fire and release them near it to place them.
5. Open the backpack and take the lighter. If you leave it unopened for **30 seconds after placing the third piece**, the parrot appears with a text reminder. Opening the backpack cancels/dismisses it.
6. Hold the lighter near the wood and press that hand's trigger to restore the fire. You can release the lighter and pick it up again.

| Control | Action |
| --- | --- |
| Left thumbstick | Walk |
| Right thumbstick left/right | Turn |
| Right thumbstick forward, aim, release | Teleport |
| Right controller A | Jump |
| Trigger | Select signs/buttons; ignite when holding the lighter near the wood |
| Hold grip / release grip | Carry / drop wood or lighter |

Use the in-game **Controls** panel for locomotion help. The lighter reminder is captioned, not a new voice recording.

## Troubleshooting

- **A demo scene appears:** choose **Campsite → Open Game Scene**. If the menu is missing, wait for compilation and check Console errors. Confirm Unity Hub opened this repository, not a new template.
- **The scene exists in Explorer but not Unity:** clear the Project panel search, choose **Assets → Refresh**, and use **Assets → Show in Explorer** to verify the project path.
- **No headset view / controllers:** connect Link first, confirm the active Meta OpenXR runtime and desktop OpenXR provider, then restart Unity/the game. Ensure controllers are awake.
- **No executable in the download:** that is the source project; use Unity or a published Windows release.
- **Missing files after extracting:** extract the entire ZIP; do not run an executable directly inside the archive.

## Validation status
See [QUEST_TESTING.md](QUEST_TESTING.md) for the interaction checklist and [MAC_SIMULATION.md](MAC_SIMULATION.md) for development preview notes.
