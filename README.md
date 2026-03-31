# Eyeshot Intel Shadow Repro

Minimal WPF + Eyeshot repro project prepared for Intel GPU driver investigation.

## Purpose

This sample loads a dense cabinet-like BRep insert scene at startup and lets the tester switch between:

- `ShadowMode=None`
- `ShadowMode=Realistic`

The goal is to compare memory usage and viewport behavior while rotating or panning the same scene.

## How To Run

1. Open the solution.
2. Run the WPF app.
3. Wait for the initial scene to load.
4. Change the shadow mode from the right panel.
5. Rotate or pan the scene for 15-30 seconds.

## Packaging

Create a distributable zip with:

```powershell
.\tools\Publish-IntelPackage.ps1
```

The zip output is created under `artifacts\dist`.

## Notes

- This repository contains an isolated repro only.
- Proprietary cabinet application code is not included.
- Extra generated files and local IDE files are ignored from source control.
