# BeatMods submission for 2026.12.28.3

Prepared for [Create Project](https://beatmods.com/create/project). Sign in and check for an existing project before creating one. Use the [release ZIP](https://github.com/Rycia/BS-Face-Tracking/releases/download/2026.12.28.3/BSFaceTracking-2026.12.28.3-bs1.40.8-1.43.0.zip) as uploaded to GitHub.

| Field | Value |
| --- | --- |
| Name | BS Face Tracking |
| BSIPA ID | BSFaceTracking |
| Author | Rycia |
| Mod version | 2026.1228.3 |
| Game | Beat Saber 1.40.8 |
| Platform | Steam PC |
| Category | Cosmetic |
| Type | BSIPA plugin |
| More info | [README](https://github.com/Rycia/BS-Face-Tracking#readme) |
| Source | [Release tag](https://github.com/Rycia/BS-Face-Tracking/tree/2026.12.28.3) |
| Screenshot | [In-game debug mirror](https://github.com/Rycia/BS-Face-Tracking/blob/2026.12.28.3/docs/debug-mirror.png) |

## Summary

Drive Custom Avatars with VRCFaceTracking. Detect facial blendshapes automatically, try eye and jaw bone tracking, and check expressions in a live mirror.

## Description

Open **Face Tracking** from the left side of the main menu. Choose Unified Expressions, ARKit, SRanipal, VRM or MMD, or let Automatic choose one mapping for the whole avatar. Converted can drive common visemes and compatible eye and jaw bones. Available movements depend on the avatar.

Use **Test** to preview expressions without tracking hardware. **OSC debug** shows live values alongside a transparent mirror. Zoom out to check full-body movement. Live tracking requires VRCFaceTracking and a compatible tracking module installed separately. Close VRChat before using tracking. The plugin reconnects automatically when OSC data resumes.

## Required dependencies

Select all three from the [verified Steam 1.40.8 catalog](https://beatmods.com/api/mods?status=verified&gameVersion=1.40.8&gameName=BeatSaber&platform=steampc). The IDs below were checked on 2026-12-28.

| Listing | Version | Project ID | Version ID |
| --- | --- | --- | --- |
| BSIPA | 4.3.6 | 1 | 1158 |
| BeatSaberMarkupLanguage | 1.12.5 | 96 | 2188 |
| Custom Avatars | 5.4.10 | 9 | 1374 |

Keep 1.43.0 on GitHub until [its verified catalog](https://beatmods.com/api/mods?status=verified&gameVersion=1.43.0&gameName=BeatSaber&platform=steampc) includes a compatible Custom Avatars dependency. Review the [approval guidelines](https://docs.google.com/document/d/15RBVesZdS-U94AvesJ2DJqcnAtgh9E2PZOcbjrQle5Y/edit?usp=sharing) before submitting.

## Reviewer notes

- The ZIP contains only Plugins/BSFaceTracking.dll. SHA-256 for the ZIP is `78d88dab0ce8e29269c5b29d6ce63cda844ae6be9e5a8005d0d8b49fe770b3b4`.
- The BSIPA manifest and product version use 2026.1228.3. The CLR reports 2026.1228.3.0. The GitHub tag and Windows file version use 2026.12.28.3.
- The plugin uses loopback UDP on ports 9000 and 9001. It writes its own VRCFT avatar definitions in `%LOCALAPPDATA%Low\VRChat\VRChat\OSC\BSFaceTracking\Avatars` and preferences in `UserData/BSFaceTracking/Avatars`. It checks for VRChat to pause OSC while that application runs.
- For a quick check, load a compatible avatar, open Face Tracking, try Test and open OSC debug. Send a float to `/avatar/parameters/v2/JawOpen` on UDP 9000. Sending 0.75 should move a matching JawOpen shape toward 75. Stop sending and check that the face returns to rest.
- Desktop checks passed on 1.40.8 with Camera2 0.6.118 temporarily disabled. Startup also stalled with that Camera2 version enabled and BS Face Tracking absent. Headset and Unity debug-player checks are pending.
