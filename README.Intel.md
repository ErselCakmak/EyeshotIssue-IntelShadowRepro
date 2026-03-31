# Eyeshot Intel Shadow Repro

This sample isolates the reported issue in a clean WPF + Eyeshot project.

## Purpose

The goal is to compare navigation memory usage between `ShadowMode=None` and `ShadowMode=Realistic` on the same cabinet-like dense BRep insert scene.

## Suggested Repro Steps

1. Run the application.
2. Wait for the dense BRep insert scene to load automatically.
3. Rotate or pan the scene for 15-30 seconds with `ShadowMode=None`.
4. Change the shadow mode to `Realistic`.
5. Repeat the same navigation.
6. Watch `Working set`, `Private bytes`, and the `Snap workload` counters on the right panel.

## What The UI Shows

- Current scene information and counts.
- Renderer, display mode, and shadow mode.
- Scene snap-group / snap-point totals.
- Working set, private bytes, managed heap.
- Snap sweeps, candidate snap points, nested block/BRep traversal counts, temp-entity rebuilds.
- Observed memory peaks for the current test pass.
- Session log for notes and screenshots.
