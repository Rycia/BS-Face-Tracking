# Compatibility checks for 2026.12.29.5

[Installation and version table](../README.md#compatibility)

One DLL was built against Beat Saber 1.37.1. It uses each game's menu stack and resolves the avatar manager and file location according to the installed Custom Avatars API. The **Back** button in the tab row returns to the main menu.

## What passed

On Steam PC 1.29.1, 1.37.1, 1.39.1, 1.40.8, 1.41.1 and 1.43.0, a temporary test plugin checked registration, a loaded avatar and hash profile, panel activation, Eye Look, Test, OSC debug and return to the main menu. The plugin received three synthetic loopback OSC values. A pose preview drove mesh weights and the mirror created a 640 × 512 texture. The helper is excluded from the release.

These checks cover startup and menu behavior. They do not measure tracking accuracy, visual clipping, gameplay performance or headset behavior. Versions outside the table have not been qualified.

## Beat Saber 1.41.1

[Custom Avatars 5.4.13](https://github.com/nicoco007/BeatSaberCustomAvatars/releases/tag/v5.4.13) requires SiraUtil 3.4.0. The 1.41.1 catalog offered 3.3.1 at test time. The upstream 3.4.0 release for 1.42.0 looks for UnityXRHelper in a different assembly. In testing, SiraUtil failed to initialize and the avatar never appeared. The preceding Custom Avatars release also failed on this game version.

If Custom Avatars already loads properly, keep your existing dependencies. Otherwise, the following optional build reproduces the dependency setup used for testing. It requires PowerShell 7, Git, the .NET 11 SDK and .NET Framework 4.7.2 targeting pack. Install BSIPA and run the game once, then close it. From a checkout of this repository, run

```powershell
./docs/Build-SiraUtil1411.ps1 -Game 'D:\BSManager\BSInstances\1.41.1'
```

The script fetches [SiraUtil v3.4.0](https://github.com/Auros/SiraUtil/tree/v3.4.0) at a pinned revision, switches to local game references, substitutes equivalent .NET Framework string syntax and writes a local manifest. It uses the upstream publicizer package from NuGet. The output is an unofficial local build under `bin/SiraUtil-1411/SiraUtil/bin/Release/net472`.

Back up your existing SiraUtil files outside Plugins. Copy **only SiraUtil.dll and SiraUtil-LICENSE.txt** from the output into the 1.41.1 Plugins folder. Keep other games on their own dependencies. The BS Face Tracking ZIP does not contain SiraUtil.

## Legacy 1.29.1

The same DLL loaded with Custom Avatars 5.3.2 and a compatible older avatar. A newer avatar bundle failed to load in Unity 2019 before mapping could begin. Use a compatible export and check the **Features** tab for detected bindings.

**Wait for SongCore to finish before quitting.** With the legacy SongCore 3.11.1 backport, closing during the initial library refresh reproduced a Unity crash even without BS Face Tracking. Two runs with BS Face Tracking exited cleanly after the refresh completed. A separate run with SongCore disabled also exited cleanly. Disabling SongCore can affect other mods. See [SongCore issue 187](https://github.com/Kylemc1413/SongCore/issues/187).
