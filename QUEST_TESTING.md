# Testing on Quest 3 from this Mac

## Backpack and lighter regression checks (Windows Quest Link)

With the Windows project running through Quest Link:

1. Pick up the first wood piece. The backpack should drop once and settle on the ground without a shoulder gesture.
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
