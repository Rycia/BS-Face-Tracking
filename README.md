# BS Face Tracking

Drive your Beat Saber avatar’s face with [VRCFaceTracking](https://github.com/benaclejames/VRCFaceTracking). The plugin reads local OSC data, finds matching blendshapes on the active Custom Avatar and smooths their weights each frame. Choose a rig convention, or let Automatic choose one for the whole avatar. Converted can move compatible eye and jaw bones even without a full set of face shapes.

**PC · Beat Saber 1.40.8 and 1.43.0 · Experimental**

[Download the latest release](https://github.com/Rycia/BS-Face-Tracking/releases/latest) · [Report an issue](https://github.com/Rycia/BS-Face-Tracking/issues)

## Compatibility

**One ZIP supports both Beat Saber 1.40.8 and 1.43.0 on PC.** Install the same file in each BSManager instance. Use the dependencies for that instance from the [installation table](#install-with-bsmanager).

For **1.43.0**, BSIPA may warn that the mod targets 1.40.8. That is the build baseline for the shared DLL. If Custom Avatars is missing from the Mods tab, install [Custom Avatars 5.4.13](https://github.com/nicoco007/BeatSaberCustomAvatars/releases/tag/v5.4.13) and its dependencies separately.

For **1.40.8**, we saw a desktop startup hang with Camera2 0.6.118, including when BS Face Tracking was absent. If you encounter it, try temporarily disabling Camera2. The desktop menu, mirror and OSC tests passed with Camera2 disabled. VR testing is pending.

## Tracking modes and mirror

**Automatic** picks one tracking mode for the entire avatar. A Unified Expressions avatar can keep its VRChat visemes without driving both sets at once. For avatars without a dedicated face rig, **Converted** uses available shapes and bones. You can also select SRanipal, VRM or MMD, switch individual features on or off per avatar, and preview an expression for two seconds.

### Check your face and body in OSC debug

![Beat Saber Face Tracking menu with the avatar-only face mirror next to OSC values and zoom controls](docs/debug-mirror.png)

Open **Face Tracking → OSC debug**. The mirror follows your head position while keeping its viewing direction fixed. Turn your head to see the side of your face. The background is transparent, and the preview camera runs only while Eye Look or OSC debug is open.

- Press **Zoom out** for a full-body tracking check. Press **Zoom in** to return to a close-up. The close-up clips geometry more than 19 cm behind the eyes. Zooming out increases that distance.
- Use **OSC filter** to search by parameter name, then **Previous page** and **Next page** to page through the results.
- **IN** shows the packet rate, received values and session duration. **OUT** counts avatar announcements. The screenshot shows the mirror waiting for OSC input.

## Install with BSManager

1. Close Beat Saber. Select your **1.40.8** or **1.43.0** instance in BSManager. The same ZIP works for both. Install it separately in each instance.
2. In **Mods**, install BSIPA 4.3.0+, BeatSaberMarkupLanguage (BSML) 1.12.5+ and [Custom Avatars](https://github.com/nicoco007/BeatSaberCustomAvatars) 5.4.10+ with their dependencies. Use builds compatible with the instance. If a mod is missing from the catalog, use its own release page.
3. Download the release ZIP above. Open the instance folder from BSManager and extract the ZIP alongside Beat Saber.exe. Check that you have **Plugins/BSFaceTracking.dll**. Avoid a second nested Plugins folder.
4. Put a compatible .avatar file in CustomAvatars. Set up VRCFaceTracking and the module for your tracking hardware. Close VRChat and start VRCFT and Beat Saber in either order.

| Beat Saber | BSIPA | BSML | Custom Avatars |
| --- | --- | --- | --- |
| 1.40.8 | 4.3.6 | 1.12.5 | 5.4.10 |
| 1.43.0 | 4.3.8 | 1.14.1 | [5.4.13](https://github.com/nicoco007/BeatSaberCustomAvatars/releases/tag/v5.4.13) |

The ZIP follows the standard BSIPA folder layout. The embedded manifest declares the dependencies. Catalog availability depends on each manager. To uninstall, close the game and remove the DLL.

## First run

Select your avatar in Custom Avatars. Open **Face Tracking** on the left of the main menu. Tracking starts enabled in **Unified Expressions**. Choose your tracking mode from the **Mode** dropdown. **Rescan** rebuilds the mapping. Turning tracking off releases OSC and restores weights and bone rotations owned by the plugin.

| Mode | Behavior |
| --- | --- |
| Unified Expressions | Native v2 shapes such as EyeClosedLeft and MouthCornerPullLeft. |
| Automatic | Scores distinct naming landmarks across all meshes, picks one mode and displays the result. Five of twelve landmarks qualify. A majority UE, ARKit or SRanipal set takes priority over secondary vowel libraries. No missing channel is filled from another mode. |
| ARKit | Maps v2 data to Apple-style names like eyeBlinkLeft and mouthSmileLeft. |
| Converted | Uses the first recognizable method per action. Jaw priority is JawOpen, MouthOpen, OpenMouth, VRChat aa, other open vowels, then a humanoid or named jaw bone. Gaze prefers shapes, then humanoid or named eye bones. Blinks prefer separate lids, then a combined shape or recognizable lid bones. |
| SRanipal | Legacy shapes including Eye_Left_Blink, Mouth_Pout and Tongue_LongStep1. |
| VRM | Recognized mesh names for blinking, gaze, vowels and optional emotions. VRM expression clips alone are insufficient. |
| MMD | Japanese mesh names including まばたき, ウィンク and あ. |

### Controls

- **Features** shows what was found. Counts refer to distinct shape names. Matching shapes are driven on every renderer.
- Use the switches on **Features** to enable or disable individual channels. Emotional approximations are opt-in. Calibrate upstream in Baballonia and VRCFaceTracking. Eye Look adjusts the movement of this avatar without changing your camera calibration.
- **Test** has a button for each expression. Select one for a two-second preview, or choose **Stop preview**. Keep tracking enabled and UDP 9000 free. No live camera is required.
- **OSC debug** lets you compare avatar movement with incoming values in the [debug mirror](#check-your-face-and-body-in-osc-debug).

### Eye Look

Open **Face Tracking → Eye Look**. The **Method** dropdown selects **Blendshapes**, **Bone rotation**, or **Bones + blendshapes**. Try Bone rotation if the OSC values move but the eyes stay still. Both methods together can exaggerate eye movement. The switches for eyelids and gaze are independent.

The six sliders set bone limits in degrees. Up, Down, In and Out default to 25°. Left and Right default to 30°. Each slider ranges from −90° to +90° in 1° steps. Set zero to stop movement in that direction or a negative angle to reverse it. Left and Right control ordinary sideways gaze. In and Out apply when the eyes point toward or away from each other.

VRCFT gaze is converted to degrees using atan, then clamped per axis. An OSC value of 0.5 gives about 26.6° with a 30° limit. A higher limit only affects movement that would otherwise be clipped. **Try** previews the full limit for two seconds. **Reset angles** restores defaults. Blendshape weights follow the original inputs, independently of the bone limits.

Older percentage settings are replaced with the default angles. Other per-avatar settings are preserved.

### Automatic avatar profiles

Tracking enablement, mode, feature switches, emotions and eye settings save automatically in each game instance under `UserData/BSFaceTracking/Avatars/<sha256>.json`. The filename is the full 64-character lowercase SHA-256 of the loaded .avatar file. Eye Look displays the first eight characters. The plugin hashes on load, avatar change and Rescan, then loads the matching settings.

Renaming a file keeps its profile. Different contents start fresh even with the same display name. Returning to an earlier file restores its settings. Old name-based profiles are left untouched and ignored. If a file cannot be read, the menu reports temporary settings instead of using another avatar’s profile.

Try a blink, smile and jaw opening. Check the avatar in a camera view. To test reconnection, close VRCFT, wait a few seconds, then reopen it. The face should ease back to rest and resume once values arrive.

## How it works

The plugin searches every skinned mesh under the spawned avatar, including inactive children. Mesh names are irrelevant. Matching ignores case and punctuation and supports common L/R suffixes. Some models include combined and individual shapes for the same movement. The plugin prefers split shapes where possible. ARKit mode converts VRCFT v2 channels into ARKit-style weights, including directional eye shapes. Some conversions are approximations. Converted assumes conventional local bone axes. Check rotations on your own avatar. Eye Look can drive bones in any mode. Arbitrary renamed shapes and controller-only expressions are unsupported.

VRCFT needs an avatar identity to select its output parameters. With VRChat closed, the plugin creates a local OSC profile for the active mode, such as **Beat Saber (Converted)**, in `%LOCALAPPDATA%Low\VRChat\VRChat\OSC\BSFaceTracking\Avatars`. It announces that profile on `/avatar/change` and listens for float parameters on `/avatar/parameters/v2/`. Every mode uses VRCFT as its source. Automatic announces the mode it selects. No VRChat login or avatar upload is required. You can delete the BSFaceTracking profile folder after uninstalling.

## Troubleshooting

- **Waiting for VRCFT** means no recognized value arrived for three seconds. VRCFT can send only changed values. Move your face and check your module. The plugin retries avatar announcements after silence.
- **OSC unavailable** usually means another app owns UDP 9000. Use loopback 127.0.0.1 with VRCFT input 9001 and output 9000. Close competing receivers. The plugin retries every five seconds and pauses while VRChat runs.
- **Values move but the face stays still** means you should check the selected mode, the match count and whether the exported mesh still contains the shapes. Other animation or lip-sync mods may write the same weights.
- **Profile error** means the game could not create or update its OSC profile. Check the BSIPA log for details.

## Build

On Windows with a recent .NET SDK and the .NET Framework 4.8 targeting pack, run PowerShell from this repository. Use the 1.40.8 instance with the dependencies above. Compiling against the older APIs keeps the binary compatible with both games. The BSIPA manifest names the baseline version only.

```powershell
./build.ps1 -Game 'D:\BSManager\BSInstances\1.40.8'
```

The DLL and release ZIP appear under bin. The loopback smoke test in tests/Smoke.cs runs independently of Unity with Bridge.cs, Shapes.cs, Modes.cs, Profile.cs and Newtonsoft.Json. It checks automatic selection on mixed rigs, the Unified Expressions and ARKit profiles, standalone and bundled OSC, a timeout and resumed input. On both game versions, desktop checks covered the menu, mirror, synthetic OSC input and return to rest. See [compatibility](#compatibility) for the test conditions.

## Versioning

GitHub tags, ZIP names and Windows file versions use yyyy.MM.dd.build, starting at 1 each day. From 2026.12.28.3 onward, the assembly version and product version follow the BSIPA manifest. The manifest uses three numeric components by combining month and day and omitting the leading zero. For example, 2026.12.28.1 uses 2026.1228.1 and 2027.01.05.2 uses 2027.105.2. Update the manifest version before building. The build script derives the four-part version automatically.
