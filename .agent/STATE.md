# Goal
Implement mobile controls by reusing desktop gameplay commands; preserve desktop behavior.

# Relevant Files
MobileControls.prefab, both UIManager prefabs, Sprites/UI/MobileControls; MobileControlsUI.cs, GameplayInput.cs, PlayerController.cs, ResourceNode.cs, Farm.cs, ThirdPersonCameraYawController.cs, UIManager.cs, PlayerInteraction.cs; SimpleInput Joystick/DragListener; GP_Device/GP_Init.

# Established Facts
GamePush MCP is unavailable. Official GamePush docs and installed SDK provide GP_Device.IsMobile(), GP_Init.isReady.
Desktop movement/jump use SimpleInput; farm/resources read original Unity LMB through GameplayInput. Mobile commands have explicit per-finger ownership; other UI fingers do not block Action.
Floating joystick uses existing JoystickArea. Mobile limits it to left half; desktop restores original full-width/lower-half bounds. A second finger cannot steal the listener.
PlayerInteraction already has a tappable Button. UI supports runtime-created views. LandscapeCanvasAdapter uses a 1920-high content root.

# Decisions
Use one mobile input adapter with per-finger ownership, early touch sampling and cached UI raycasts on touch begin. Action touch also owns camera look.
Keep gameplay routines and desktop Unity input behavior. Instantiate an authored mobile prefab in existing UI root. User controls sprites, colors, sizes and positions in the prefab; no procedural UI graphics or runtime recoloring.

# Completed
UIManager instantiates MobileControls.prefab, referenced by both UIManager prefabs. Ordinary Button/Image/CanvasRenderer components define Jump/Action; six static white PNG sprites are in Sprites/UI/MobileControls. Root MobileControlsUI exposes five Action Sprite fields; Jump is assigned directly on Jump/Icon Image. Runtime only selects context sprites, handles visibility/input and scales the authored group to the safe area.
WebGL GameplayInput uses GP_Device.IsMobile after GP_Init.isReady (cached), with native Unity fallback before SDK readiness. Editor explicitly loads GP_SettingsWrap and reads its current platformSettings.IsMobile without caching or SDK-readiness dependency.
Farm/resources reuse existing action routines; mobile availability checks nearby soils/resources and inventory space without allocating physics queries.
Joystick activation is confined to left half on mobile; second fingers cannot steal its listener. Forced release clears listener ownership.
Mobile Action retains its finger outside the button and shares it with camera look. HUD/prompt/Jump touches cannot initiate camera look. Focus/pause/modal UI reset commands.
Editor and non-Editor WebGL conditional compilation passed for SimpleInput.Runtime (34 sources) and Assembly-CSharp (257 sources), using Unity-bundled Roslyn with existing references.
29 deterministic checks passed against production input/UI code with fake Unity APIs: concurrent controls, ownership, cancellations, live device switching, authored color/position/Jump preservation and configured context sprites. Prefab local references, required renderers, sprite GUIDs and both UIManager links were statically validated; sprite art was visually inspected outside Unity.
Validation harness and compile artifacts are outside repository in %TEMP%/FarmMobileControlsValidation. Existing .meta GUIDs and serialized assets were preserved; new scripts have .meta files.
Removed MobileControlIcon procedural Graphic and its .meta. New prefab explicitly serializes CanvasRenderer alongside each Image.
GamePush editor simulation was IsMobile: 1; set GP_PlatformSettings.asset IsMobile to 0 for desktop testing. Change via Edit > Project Settings > GamePush > Platform settings asset > Device > Is Mobile. Editor now picks up flag changes live; joystick bounds are restored when returning to desktop, held commands are reset, and mobile UI hides. WebGL SDK detection does not read this emulator setting.
Fixed stale Editor mobile mode: GP_Settings defaults to mobile before GP_SettingsWrap loads, and the former input cache retained that result.
PlayerInteraction no longer assigns background colors. User-modified InteractionPrompt.prefab remained byte-for-byte unchanged during prefab migration; user-modified tapHere.png was also untouched.

# Next
Device smoke test: enable GamePush mobile simulation before Play, then test WebGL on a phone with joystick + Action drag, HUD/prompt taps, Jump, mining/farming, inventory full, focus loss and safe area/orientation changes.

# Issues
No actual Unity Play Mode, rendered UI, WebGL build, or phone testing was executed. Compilation and deterministic tests do not replace device validation.
