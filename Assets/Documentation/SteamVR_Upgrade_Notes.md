# Upgrading the SteamVR plugin

The project uses SteamVR 2.8.5b with the OpenVR XR package 1.2.4. The plugin needs a small patch, because the overlay runs next to the game instead of as the main VR app. It was [first made in 2019](https://github.com/boyestrous/elite-vr-cockpit/commit/2310748).

## Reapply the patch in `Assets/SteamVR/Scripts/SteamVR.cs`

Search the current file for `isStandalone` to find every part:

- the `isStandalone` property and the `InitializeStandalone` method
- the early `return true` in `enabled`. Without it, SteamVR remembers whether OpenVR was found the first time it looked, which can be before the overlay connects
- the checks in `ReportGeneralErrors` and `CreateInstance`

## Leave out of `Assets/SteamVR`

- `Input/ExampleJSON`
- `InteractionSystem/Longbow` and `InteractionSystem/Samples`
- `OpenVRUnityXRPackage`. Copy only its `.tgz` file, into the project's `Packages` folder. Unity 6.3 rejects packages stored inside `Assets`
- `SteamVR_URP_Materials.unitypackage`

## Check afterwards

- `Packages/manifest.json` points to the new OpenVR `.tgz` file in `Packages`.
- `Assets/SteamVR_Resources/Resources/SteamVR_Settings.asset` still has `trackingSpaceOrigin: 0` (seated). The plugin recreates it as standing, which lifts the player's view in the game.
- The OpenVR settings still use the **Overlay** application type, with **Multi Pass** stereo rendering.
- **Active Input Handling** in the Player settings is **Input Manager (Old)**. With **Both**, SteamVR 2.8.5b doesn't compile unless the Input System package is installed.
- The overlay can be stopped and started again without leaving Play mode.
