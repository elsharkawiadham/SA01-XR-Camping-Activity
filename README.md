# Campsite — XR Individual Assignment

A guided VR campsite experience for **Meta Quest 3 connected to a Windows PC through Quest Link**. Explore the park, cross the bridge, experience a rain shower, and restore the campfire with help from a parrot guide.

**The game scene is [`Assets/NightParkDigitalTwin.unity`](Assets/NightParkDigitalTwin.unity).** This repository is one Unity project, containing the modified game. Imported asset/sample folders support the project; their demo scenes are not the game and are excluded from the game's build.

## Choose your download

| Goal | What you need |
| --- | --- |
| Play without Unity | A `Campsite-Windows-….zip` executable package from [Releases](https://github.com/elsharkawiadham/SA01-XR-Individual-Assignment/releases), when published |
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

## Play a packaged Windows release

1. Download the named Windows game ZIP from Releases, if available.
2. Extract the **entire** archive to a local folder.
3. Connect Quest Link as described above, then double-click **Campsite.exe**.
4. Keep the executable, `Campsite_Data`, `UnityPlayer.dll`, and all other packaged files together. No Unity installation is required for an executable release.
5. Close the PC game window with **Alt+F4** to exit. Relaunch to restart the activity.

## Open the source project in Unity on Windows

1. Install **Unity Hub** and **Unity 6000.6.0f1**, the version recorded in `ProjectSettings/ProjectVersion.txt`.
2. Download and fully extract the repository ZIP, or run:

   ```powershell
   git clone https://github.com/elsharkawiadham/SA01-XR-Individual-Assignment.git
   ```

3. In Unity Hub, choose **Add → Add project from disk**. Select the extracted folder containing **Assets**, **Packages**, and **ProjectSettings**. Do not create a new VR template project or import this project into another one.
4. Open it using the matching Editor and wait for package downloads, asset import, and script compilation. The first import can take several minutes.
5. On a fresh checkout the campsite scene opens automatically after importing. You can always choose **Campsite → Open Game Scene**. Existing unsaved scenes are not replaced automatically.
6. Under **File → Build Profiles**, select the **Windows** platform and switch to it if necessary. Under **Edit → Project Settings → XR Plug-in Management**, check the desktop platform has **OpenXR** and **Initialize XR on Startup** enabled. In OpenXR settings verify the **Oculus Touch Controller Profile** and resolve relevant Project Validation errors.
7. Connect Quest Link, then press **Play**. Stop Play before editing or building.

Unity's [Build Profiles guide](https://docs.unity.com/en-us/engine/6000.0/manual/building-and-publishing/build-settings/create-build-profile) explains installing platform support and switching targets.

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

## Create the folder teachers can run

On the Windows development PC, after testing in Play mode:

1. Ensure Windows is the active build target and its build support is installed for the matching Unity version.
2. Select **Campsite → Build Windows Game**. Save scene changes when asked.
3. The command builds **only the campsite scene** into a fresh `Builds/Campsite-Windows-<timestamp>/` folder and creates a matching ZIP containing the whole build plus `START_HERE.txt`.
4. Extract that ZIP into a separate folder and test `Campsite.exe` with Quest Link: movement, both controllers, all three wood pieces, backpack, 30-second hint, lighter release/re-grab, and ignition.
5. Publish the tested ZIP as a **GitHub Release asset**. Give teachers the release link, not the source ZIP. Include the tested commit, PC/headset setup, and any known limitations in the release notes.

Build output is ignored by Git. Commit source changes normally; distribute executables using Releases. Do not copy `Library`, `Temp`, or another computer's Unity cache into the project.

## Troubleshooting

- **A demo scene appears:** choose **Campsite → Open Game Scene**. If the menu is missing, wait for compilation and check Console errors. Confirm Unity Hub opened this repository, not a new template.
- **The scene exists in Explorer but not Unity:** clear the Project panel search, choose **Assets → Refresh**, and use **Assets → Show in Explorer** to verify the project path.
- **No headset view / controllers:** connect Link first, confirm the active Meta OpenXR runtime and desktop OpenXR provider, then restart Unity/the game. Ensure controllers are awake.
- **No executable in the download:** that is the source project; use Unity or a published Windows release.
- **Missing files after extracting:** extract the entire ZIP; do not run an executable directly inside the archive.

## Validation status

The backpack/hint/lighter logic previously passed an automated Unity scene check on macOS. This does **not** establish Windows build compatibility, headset performance, comfort, or physical controller behavior. A Windows executable and hardware verification remain required before calling a release tested.

See [QUEST_TESTING.md](QUEST_TESTING.md) for the interaction checklist and [MAC_SIMULATION.md](MAC_SIMULATION.md) for development preview notes.
