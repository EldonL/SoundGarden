# SoundGarden

## Project conventions

- Every GameObject in every scene must be a prefab instance or part of a prefab hierarchy. Store project-owned prefabs in `Assets/_SoundGarden/Prefabs/`. Instantiate prefabs for runtime objects too.
- Use the Unity Editor version pinned in `ProjectSettings/ProjectVersion.txt` (currently `6000.3.28f1`). Keep the existing project and Editor version unless the user requests an upgrade.
- Target Android on PICO OS 6 using the native PICO XR loader, URP and XR Hands. Keep the OS 6 SDK in `Packages/manifest.json`. Avoid the legacy PICO Unity Integration SDK.
- Keep project assets under `Assets/_SoundGarden/`. Preserve Unity `.meta` files and GUIDs when moving assets. Leave imported samples and package caches unchanged unless the task specifically requires edits.

## GitHub Issues

- Use GitHub Issues on the repository's `origin` as the shared task list. At the start of issue-related work, use `gh` to refresh the relevant issues and read recent comments. Check for duplicates before creating tickets.
- Before reporting progress, recheck the issue and include its link. Preserve teammates' edits. Only post updates, change assignments or close issues when authorized. If GitHub is unavailable, report what remains unsynced.

## Cup Toss

- The scene is `Assets/_SoundGarden/Scenes/CupToss.unity`. The game creates its table, cups, ball and diagnostics at runtime in `Assets/_SoundGarden/Scripts/CupTossTestingSample/CupTossGame.cs`.
- Keep the Android experience hands-only. Guard desktop preview controls with `UNITY_EDITOR`. Preserve close-range and distance grabs, tracking-loss recovery and passthrough.

## Testing and user control

- Leave opening Unity, entering Play Mode, building APKs and launching the emulator to the user unless they explicitly request the action. Permission to control the emulator window applies only to the session in which it was granted.
- For file-only changes, review the diff and run `git diff --check`. Identify anything that still needs compilation or runtime verification.
- Report Editor and emulator tests separately. A desktop keyboard test cannot verify XR hand input. For emulator tests, check that the room and game objects are visible, both hands report fingertip data, a pinch grabs the highlighted ball, and releasing it can score. Verify Reset and New Ball.

## Android builds

Open **File → Build Profiles**, switch the active platform to **Android**, and check that the scene you want to test is enabled. Use **CornerStone** for the kitchen objects and interaction demo. Save each platform's APK under a different filename.

### Meta Quest

1. Select **SoundGarden → Android → Prepare Quest Build** to select the Android OpenXR loader. Wait for Unity to finish compiling.
2. Connect the Quest by USB with developer mode enabled. Accept the USB debugging prompt in the headset if it appears.
3. In **File → Build Profiles**, select the Quest under **Run Device**, then click **Build And Run**. If you chose **Build**, use `adb devices -l` to identify the Quest and run `adb -s <quest-serial> install -r <quest-apk>`.
4. In CornerStone, use your tracked hands to pick up and release the carrot, kitchen knife, and pepper shaker.

### PICO OS 6 emulator

1. Select **SoundGarden → Android → Prepare PICO Build** to select the native PICO loader. Wait for Unity to finish compiling.
2. In **File → Build Profiles**, click **Build** and save the PICO APK.
3. Start **SpaceProgramXR** from your configured PICO CLI environment with `pico-cli emulator start --avd SpaceProgramXR`. Wait for the emulator Home screen.
4. Drag the PICO APK onto the emulator window, or use `pico-cli device list` and then `pico-cli app install <pico-apk> --replace --device <emulator-serial>`. Open SoundGarden from the emulator app library.
5. In CornerStone, pick up and release all three kitchen objects with emulator hand tracking.

Run the appropriate **Prepare** command when switching platforms. Unity keeps the last selected Android loader for subsequent builds.


<!-- pico-cli:plugin-context:pico-unity-agentic-tools:start -->
## Plugin Context

Also read `./PICO-UNITY-AGENTIC-TOOLS.AGENTS.md` for PICO Unity plugin guidance.
<!-- pico-cli:plugin-context:pico-unity-agentic-tools:end -->
