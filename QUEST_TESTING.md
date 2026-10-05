# Testing on Quest 3 from this Mac

## Interaction repair acceptance (Windows Quest Link)

- Build the first fire using three chopped logs, then repeat with a mix of original sticks and chopped logs. Release at the rim or above the fire: each piece should snap exactly once and the third should unlock the lighter.
- Grab the axe in each hand: the lower handle should sit in the palm. Test three separate swings and three trigger presses near the stump; holding the trigger must not produce repeated cuts.
- Open the tent for the first time: the parrot should explain right-controller B once, with captions. Close/reopen and confirm no repetition.
- Press B to crouch, walk inside, and try standing under the roof: the player should remain crouched. Walk outside and press B to stand. Check hands, walking, turning and teleporting while crouched. Desktop preview uses C.

Automated repair check: `InteractionRepairPlayCheck.Run` checks initial chopped-log placement, ignition, handle anchor, cut cooldown, crouch height and roof clearance. These checks do not replace controller comfort and collision testing on Quest Link.

## Survival interaction acceptance (Windows Quest Link)

Validation on macOS (2026-10-02): survival logic check and original backpack/lighter regression passed. Open-tent and nighttime lighting previews were rendered and inspected. Point lights were enabled in the Performance URP configuration, and baked daytime illumination is removed at sunset. The automated timer check advances the internal clock. Physical axe swings, tent entry, night visibility, performance, and the full real-time sequence still require Windows Quest Link testing before a release.

- Release each initial wood piece from either hand at the edge of the expanded fire zone (about 1.25 m horizontally, up to 1.5 m above/below its centre). It should snap to the stack exactly once; farther releases should fall normally.
- Before starting the fire quest, open/close the tent by selecting it. Enter while crouching beside the front pole, close from inside using the handle, then reopen and leave. Check that the open tent's collider does not block the doorway or trap the player.
- Pick up the axe with either hand. Three distinct swings into the stump should create one loose log; resting the head on the stump must not generate repeated cuts. Also test selecting the stump with the held axe nearby. Dropping the axe must stop cutting.
- Drop chopped wood near a lit fire: fuel increases, and each log is consumed only once. At full capacity it must remain available. Use up loose logs and confirm further chopping works.
- Verify sunset does not begin before six minutes from the first ignition. It fades over 40 seconds, and the night voice/captions occur once. Relighting must not reset the timer.
- Let fuel run down: flame, light and sound diminish, then stop. Add wood and use the held lighter to relight. Confirm fuel added to an extinguished fire does not ignite by itself.
- Toggle both lanterns during day and night. At full darkness confirm no environmental light remains; only fire and switched-on lanterns illuminate the scene. Check stereo readability of the fuel HUD and night captions.
- Throw the axe, lighter, or chopped log beyond the play area and verify recovery. Check repeated chopping stays responsive and does not build up unlimited loose objects.

Automated logic check: `CampsiteSurvivalCheck.Run` via Unity `-executeMethod` in batch mode (omit `-quit`). The test advances the internal clock to check the six-minute boundary; a real-time Windows playthrough is still required. Dangerous-animal AI is not included.

## Backpack and lighter regression checks (Windows Quest Link)

With the Windows project running through Quest Link:

1. Pick up the first wood piece. The backpack should drop once and settle beside your current headset position without a shoulder gesture. Repeat after physically walking away from the tracking origin, and while crouched. If the floor is temporarily unavailable, move to clear ground: the pending drop should retry automatically.
2. Place all three pieces in the bonfire. Confirm no lighter reminder appears before the third piece or during the following 30 seconds.
3. Leave the backpack untouched. After 30 seconds the parrot should appear with a caption explaining how to open the backpack and take the lighter. Existing speech finishes before the reminder appears. The caption lasts 10 seconds and appears only once.
4. Repeat the sequence and open the backpack before the timeout. The reminder should not appear. Opening while the reminder is visible should dismiss it.
5. Take the lighter with each hand in turn. Release grip away from the fire: it should fall, collide with the ground, and remain available to pick up again. Trigger while it is dropped must not ignite the fire.
6. Pick it up again, hold it near the wood, and press that hand's trigger to light the fire. Confirm it can still be released afterward.

The automated scene check is available at **Tools > Nature Project > Test Backpack Hint And Lighter Release**. It checks the timer, cancellation, and both-hand release logic; physical controller and headset validation still requires Windows Quest Link. The new reminder is captioned, with no recorded voice clip.

The scene is not yet hardware-verified. Unity Play mode on macOS cannot use Quest Link. Test real head tracking and Touch controllers by installing an Android build on the headset.

## One-time setup

1. In Unity Hub, open Installs, find Unity 6000.6.0f1, and choose Add modules. Install Android Build Support with Android SDK & NDK Tools and OpenJDK. This installation currently only has MacStandaloneSupport.
2. Set up a Meta developer account and enable Developer Mode for the headset in the Meta Horizon mobile app.
3. Connect the powered-on Quest to the Mac using a USB data cable. Put on the headset and accept Allow USB debugging for this Mac. macOS does not require the Windows USB driver.

## First test build

1. Save the current scene. Open File > Build Profiles, add/select Meta Quest if available, otherwise Android, and switch to that platform.
2. Verify the build scene list contains enabled `Assets/NightParkDigitalTwin.unity`. If the profile overrides the global scene list, update that list too.
3. Under XR Plug-in Management's Android tab, verify OpenXR and Initialize XR on Startup. In OpenXR settings verify the Oculus Touch controller interaction profile and run Project Validation for Android.
4. Verify ARM64 and IL2CPP in Player settings. Set a unique application identifier for this assignment before installing alongside other template builds.
5. Select the connected Quest as Run Device. Enable Development Build for the first diagnostic build, and use Build And Run to make an APK and install it.

## Checks inside the headset

- Head movement immediately changes the view; controller tracking is correct.
- Movement is available without selecting a sign option. Check left-stick movement and right-stick turning.
- The opening begins dark and gradually brightens. Verify it is comfortable and head tracking remains responsive throughout.
- Walk from grass onto the bridge and all the way across without snagging or falling.
- Press A on the right controller to jump. The proximity prompt should mention A, not Space.
- Point at the optional teleport button and select it; check the fade, landing height, and direction.
- Check that the parrot speech is intelligible, audio appears from the right, ambient audio is quieter during speech, and wood footsteps differ from grass.
- Repeat without restarting the headset; watch for performance drops, stuttering, missing materials, or console errors.

Keep findings as pass/fail notes. Editor tests cannot establish headset comfort, performance, or controller correctness.

Official setup: https://developers.meta.com/horizon/documentation/unity/unity-env-device-setup/
Required modules: https://developers.meta.com/horizon/documentation/unity/unity-development-requirements/
