# BS Face Tracking

Drive your Beat Saber avatar’s face with [VRCFaceTracking](https://github.com/benaclejames/VRCFaceTracking). The plugin reads local OSC data, finds matching blendshapes on the active Custom Avatar and smooths their weights each frame. You can switch between Unified Expressions and ARKit without rebuilding the avatar.

**PC · Beat Saber 1.43.0 · Experimental**  
[Download the test build](https://github.com/Rycia/BS-Face-Tracking/releases/latest) · [Report an issue](https://github.com/Rycia/BS-Face-Tracking/issues)

## Install with BSManager

1. Close Beat Saber. Select your **1.43.0** instance in BSManager.
2. In **Mods**, install BSIPA 4.3.0+, BeatSaberMarkupLanguage (BSML) 1.14.1+ and [Custom Avatars](https://github.com/nicoco007/BeatSaberCustomAvatars) 5.4.13+ with their dependencies. Use builds compatible with the instance. If a mod is missing from the catalog, use its own release page.
3. Download the release ZIP above. Open the instance folder from BSManager and extract the ZIP alongside Beat Saber.exe. Check that you have **Plugins/BSFaceTracking.dll**. Avoid a second nested Plugins folder.
4. Put a compatible .avatar file in CustomAvatars. Set up VRCFaceTracking and the module for your tracking hardware. Close VRChat and start VRCFT and Beat Saber in either order.

The ZIP follows the standard BSIPA folder layout. The embedded manifest declares the dependencies. Catalog availability depends on each manager. To uninstall, close the game and remove the DLL.

## First run

Select your avatar in Custom Avatars. Open **Face Tracking** on the left of the main menu. Tracking starts enabled in **Unified Expressions** mode. Your choices persist between sessions.

| Control | What to check |
| --- | --- |
| Toggle tracking | Disabling releases the OSC socket and restores the original weights. |
| Switch type | Use Unified Expressions for names like EyeClosedLeft and MouthCornerPullLeft. Choose ARKit for eyeBlinkLeft and mouthSmileLeft. |
| Rescan | Refresh the count of matching blendshapes and meshes after a model change. A partial match only drives the available shapes. |
| OSC debug | Watch the five strongest input values, the latest recognized parameter and the incoming and outgoing counts. OUT counts local avatar announcements, not acknowledgments. |

Try a blink, smile and jaw opening. Check the avatar in a camera view. To test reconnection, close VRCFT, wait a few seconds, then reopen it. The face should ease back to rest and resume once values arrive.

## How it works

The plugin searches every skinned mesh under the spawned avatar, including inactive children. Mesh names are irrelevant. Matching ignores case and punctuation and supports common L/R suffixes. Some models include combined and individual shapes for the same movement. The plugin prefers split shapes where possible. ARKit mode converts VRCFT v2 channels into ARKit-style weights, including directional eye shapes. Some conversions are approximations. Eye bones, custom animation controllers and arbitrary renamed shapes are outside this release.

VRCFT needs an avatar identity to select its output parameters. With VRChat closed, the plugin creates a local OSC profile named **Beat Saber (Unified Expressions)** or **Beat Saber (ARKit)** in `%LOCALAPPDATA%Low\VRChat\VRChat\OSC\BSFaceTracking\Avatars`. It announces that profile on `/avatar/change` and listens for float parameters on `/avatar/parameters/v2/`. Both modes use VRCFT as the source. No VRChat login or avatar upload is required. You can delete the BSFaceTracking profile folder after uninstalling.

## Troubleshooting

- **Waiting for VRCFT** means no recognized value arrived for three seconds. VRCFT can send only changed values. Move your face and check your module. The plugin retries avatar announcements after silence.
- **OSC unavailable** usually means another app owns UDP 9000. Use loopback 127.0.0.1 with VRCFT input 9001 and output 9000. Close competing receivers. The plugin retries every five seconds and pauses while VRChat runs.
- **Values move but the face stays still** means you should check the selected mode, the match count and whether the exported mesh still contains the shapes. Other animation or lip-sync mods may write the same weights.
- **Profile error** means the game could not create or update its OSC profile. Check the BSIPA log for details.

## Build

On Windows with a recent .NET SDK and the .NET Framework 4.8 targeting pack, run PowerShell from this repository. Supply the instance containing the dependencies above.

```powershell
./build.ps1 -Game 'D:\BSManager\BSInstances\1.43.0'
```

The DLL and release ZIP appear under bin. The loopback smoke test in tests/Smoke.cs runs independently of Unity with Bridge.cs, Shapes.cs and Newtonsoft.Json. It checks both profiles, standalone and bundled OSC, a timeout and resumed input. Desktop testing on 1.43.0 confirmed live Baballonia and VRCFT input, mesh weight changes in both modes, menu loading and recovery after restarting VRCFT. Headset testing is still pending.

## Versioning

Releases, ZIPs and DLLs use yyyy.MM.dd.build, starting at 1 each day. BSIPA requires three numeric components, so the manifest combines month and day and omits the leading zero. For example, 2026.12.28.1 uses 2026.1228.1 and 2027.01.05.2 uses 2027.105.2. Update the manifest version before building. The build script derives the four-part version automatically.
