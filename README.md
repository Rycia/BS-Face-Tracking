<div align="center">

# BS Face Tracking

Bring your gaze, blinks and expressions to your Beat Saber avatar with [VRCFaceTracking](https://github.com/benaclejames/VRCFaceTracking).

**PC · Beat Saber 1.37.1 – 1.43.0 · Legacy 1.29.1 · Experimental**

[**Download 2026.12.29.5**](https://github.com/Rycia/BS-Face-Tracking/releases/download/2026.12.29.5/BSFaceTracking-2026.12.29.5-universal.zip) · [Install with BSManager](#install-with-bsmanager) · [All releases](https://github.com/Rycia/BS-Face-Tracking/releases) · [Report an issue](https://github.com/Rycia/BS-Face-Tracking/issues)

![Test tab showing a scrollable list of combined expressions beside a zoomable avatar mirror](docs/test.png)

*Try 84 poses in the mirror, including combinations like Blink + squint and Jaw + seal.*

</div>

## Install with BSManager

**One ZIP works across the tested versions.** Repeat these steps for each BSManager instance you use.

1. Close Beat Saber and select a [tested instance](#compatibility) in BSManager.
2. Under **Mods**, install BSIPA, BeatSaberMarkupLanguage (BSML), [Custom Avatars](https://github.com/nicoco007/BeatSaberCustomAvatars) and their dependencies. Choose versions compatible with your instance.
3. Download the **BSFaceTracking** ZIP from [Releases](https://github.com/Rycia/BS-Face-Tracking/releases/latest). Open the instance folder from BSManager and extract the ZIP beside `Beat Saber.exe`. Check that the result is `Plugins/BSFaceTracking.dll`.
4. Put your `.avatar` file in `CustomAvatars`. For live tracking, configure your hardware module and calibration in VRCFaceTracking (VRCFT) or your tracking app.
5. Close VRChat. Start Beat Saber and VRCFT in either order. Select your avatar in **Avatars**, then open **Face Tracking** on the left of the main menu.

### Compatibility

The same DLL was tested in the following PC instances. Use the dependencies for your game version. Other patches are unverified, including versions between 1.29.1 and 1.37.1.

| Beat Saber | BSIPA | BSML | Custom Avatars | SiraUtil |
| --- | --- | --- | --- | --- |
| 1.29.1 (legacy) | 4.3.6 | 1.6.10 | 5.3.2 | 3.1.2 |
| 1.37.1 | 4.3.6 | 1.11.4 | 5.4.1 | 3.1.11 |
| 1.39.1 | 4.3.6 | 1.12.4 | 5.4.6 | 3.1.14 |
| 1.40.8 | 4.3.6 | 1.12.5 | 5.4.10 | 3.2.1 |
| 1.41.1¹ | 4.3.8 | 1.14.1 | 5.4.13 | 3.4.0 rebuilt for 1.41.1 |
| 1.43.0 | 4.3.8 | 1.14.1 | [5.4.13](https://github.com/nicoco007/BeatSaberCustomAvatars/releases/tag/v5.4.13) | 3.4.0 |

¹ **1.41.1 needs an extra step.** Custom Avatars 5.4.13 requires SiraUtil 3.4.0. The catalog offered 3.3.1 during testing, and the upstream 3.4.0 binary targets 1.42.0. Our test used a [local build against 1.41.1](docs/Compatibility.md#beat-saber-1411). SiraUtil is a separate dependency.

**1.29.1** requires avatars exported for Unity 2019. If you use SongCore 3.11.1, wait for the song scan to finish before quitting to avoid a [reported exit crash](https://github.com/Kylemc1413/SongCore/issues/187).

BSIPA may display a game version warning because the manifest specifies the **1.37.1** build baseline. Use the **Back** button in the Face Tracking tab bar to return to the main menu. See [test results and legacy notes](docs/Compatibility.md) for details.

## Features

![Features tab showing the tracking mode, individual feature switches, detected bindings and profile ID](docs/features.png)

Tracking starts enabled in **Unified Expressions**. If you’re unsure which shapes your avatar uses, choose **Automatic**. It scans every skinned mesh and selects one naming convention for the avatar, so a dedicated face rig can coexist with an unused set of speech visemes.

Use the switches to control gaze, eyelids, brows, jaw, mouth, cheeks and tongue independently. **Emotions** enables optional approximations on supported rigs. **Rescan** rebuilds the mapping. Check the counts at the bottom to see what the plugin found.

<details>
<summary><strong>Choose a tracking mode</strong></summary>

| Mode | What to look for on your avatar |
| --- | --- |
| Unified Expressions | Shapes such as `EyeClosedLeft`, `MouthClosed` and `MouthCornerPullLeft`. |
| ARKit | Apple-style names such as `eyeBlinkLeft` and `mouthSmileLeft`. |
| SRanipal | Legacy names such as `Eye_Left_Blink`, `Mouth_Pout` and `Tongue_LongStep1`. |
| VRM | Blink, gaze, vowel and optional emotion shapes. Expression clips alone are insufficient. |
| MMD | Japanese shape names such as `まばたき`, `ウィンク` and `あ`. |
| Converted | Try this on an avatar without a dedicated face rig. It looks for familiar mouth shapes and visemes, then falls back to jaw and eye bones where available. |

Automatic scores distinct names across meshes. A majority UE, ARKit or SRanipal match takes priority over secondary vowel sets. Converted is the fallback when no convention qualifies.

</details>

### Automatic avatar profiles

The plugin saves settings when you edit them and loads them when you start the game or change avatars. Each instance stores its profiles in `UserData/BSFaceTracking/Avatars/<sha256>.json`. The menu shows the first eight characters of the file hash.

Renaming the same avatar preserves its settings. Updating its contents starts a fresh profile. Switching back to the old file restores the old settings. If the avatar file cannot be read, the menu reports temporary settings.

## Eye Look

![Eye Look with linked direction pairs, degree sliders, Try buttons and live gaze readings](docs/eye-look.png)

Choose **Blendshapes**, **Bone rotation** or **Bones + blendshapes**. If the gaze values move but the eyes stay still, try **Bone rotation** first. Using both can exaggerate movement.

| Linked pair | Default endpoints | Movement |
| --- | --- | --- |
| Up / Down | +25° / −25° | Vertical gaze |
| Left / Right | −30° / +30° | Sideways gaze |
| In / Out | +25° / −25° | Eyes moving toward or away from each other |

- **Drag a slider** to adjust the angle at full input from −90° to +90°. Bone rotation scales linearly. At a 40° setting, 50% input produces 20° of rotation. Gaze blendshapes use the original inputs.
- **Click the chain** to edit each direction separately. Relinking copies the top slider’s angle with the opposite sign. Existing asymmetric pairs start unlocked.
- **Try** previews full input for two seconds. **Reset angles** restores the defaults. The screenshot shows a customized profile.

## Test expressions

Open **Test** to use the [large mirror](#bs-face-tracking) without leaving settings. Scroll through combinations, gaze, eyelids, brows and cheeks, jaw, mouth and lips, and tongue. Each pose lasts two seconds. Select **Stop preview** to return to live input immediately. Keep tracking enabled and UDP 9000 free. You can preview poses without cameras.

**Expression limits** is on by default and saves per avatar. Try the same combination with the switch on and off.

| Preview | What to watch |
| --- | --- |
| Blink + squint | Squint fades as each eyelid closes. |
| Jaw + seal | A rig with a lip seal can keep the jaw moving beneath closed lips. SRanipal splits the motion between jaw and ape shape. Simpler rigs reduce jaw opening. |
| Funnel + tongue | Tongue extension decreases as the lips narrow. |
| Roll + lift | Lip roll eases as the upper lip lifts. |

The preview and live tracking share the same mapping. Missing shapes and disabled features can leave part of a pose still. The mirror shows only the avatar and keeps its viewing direction fixed as you turn your head. Zooming out includes more of the body.

## OSC debug

![OSC debug receiving live eye and mouth values alongside the mirror, packet counts, filter and log toggle](docs/osc-debug.png)

Filter by parameter name and page through the results. **IN** shows raw VRCFT values before expression limits. **OUT** counts avatar announcements. If the eyes barely move, compare the incoming `EyeLeftY` and `EyeRightY` values with the full-range **Try** preview.

**Log OSC (1 MB)** records recent activity in `UserData/BSFaceTracking/OSC.log`. It starts off each launch. Turning it off keeps the file. The oldest entries are trimmed at 1,000,000 bytes.

Each line includes local time down to milliseconds. **GAZE** entries show input and target bone angles before smoothing about ten times per second. Negative Unity pitch points up. Preview entries use simulated inputs. Review the log before sharing it because it contains facial tracking data.

## How it works

The plugin searches every skinned mesh under the spawned avatar, including inactive children. Mesh names are irrelevant. Matching ignores case and punctuation and supports common L/R suffixes. Some models include combined and individual shapes for the same movement. The plugin prefers split shapes where possible. ARKit mode converts VRCFT v2 channels into ARKit-style weights, including directional eye shapes. Some conversions are approximations. Converted assumes conventional local bone axes. Check rotations on your own avatar. Eye Look can drive bones in any mode. Arbitrary renamed shapes and controller-only expressions are unsupported.

VRCFT needs an avatar identity to select its output parameters. With VRChat closed, the plugin creates a local OSC profile for the active mode, such as **Beat Saber (Converted)**, in `%LOCALAPPDATA%Low\VRChat\VRChat\OSC\BSFaceTracking\Avatars`. It announces that profile on `/avatar/change` and listens for float parameters on `/avatar/parameters/v2/`. Every mode uses VRCFT as its source. Automatic announces the mode it selects. No VRChat login or avatar upload is required. You can delete the BSFaceTracking profile folder after uninstalling.

## Troubleshooting

- **Waiting for VRCFT** means no recognized value arrived for three seconds. VRCFT can send only changed values. Move your face and check your module. The plugin retries avatar announcements after silence.
- **OSC unavailable** usually means another app owns UDP 9000. Use loopback 127.0.0.1 with VRCFT input 9001 and output 9000. Close competing receivers. The plugin retries every five seconds and pauses while VRChat runs.
- **Values move but the face stays still** means you should check the selected mode, the match count and whether the exported mesh still contains the shapes. Other animation or lip-sync mods may write the same weights.
- **Profile error** means the game could not create or update its OSC profile. Check the BSIPA log for details.

## Credits

The expression mixer draws on [Jerry’s Face Tracking Templates](https://github.com/Adjerry91/VRCFaceTracking-Templates) by Adjerry91, including the [native VRChat templates](https://github.com/Adjerry91/VRCFaceTracking-Templates/tree/8.0.5) and [legacy OSC controllers](https://github.com/Adjerry91/VRCFaceTracking-Templates/tree/7.0.5). BS Face Tracking implements its own approximations. The download contains only the plugin DLL.

<details>
<summary><strong>Build and versioning</strong></summary>

## Build

On Windows with a recent .NET SDK and the .NET Framework 4.8 targeting pack, run PowerShell from this repository. Use the 1.37.1 instance with the dependencies above. Compiling against the older APIs keeps the binary compatible across the tested versions. The BSIPA manifest names the baseline version only.

```powershell
./build.ps1 -Game 'D:\BSManager\BSInstances\1.37.1'
```

The DLL and ZIP appear under `bin`. The standalone [smoke tests](tests/Smoke.cs) cover avatar profiles, eye angles, expression limits, pose inputs, OSC loopback and log rollover.

GitHub tags, ZIPs and Windows file versions use `yyyy.MM.dd.build`. The BSIPA manifest combines month and day into one number, so release `2026.12.29.5` appears as `2026.1229.5` in BSIPA.

</details>
