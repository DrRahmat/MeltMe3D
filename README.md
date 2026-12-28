# 🧊 MELT ME! 3D — Unity URP Android Project

A modular, playable **Unity 6 (URP) Android** project featuring crystal-clear ice shaders, dynamic melting physics, one-finger touch sliding, pooled wet water trails, narrow-gap shrinking mechanics, heat zones, frost pickups, checkpoints, adaptive 60 FPS quality scaling, and a one-click kitchen level builder.

> **Note:** This project was generated inside an Android environment without the Unity Editor binary installed, so it has not been compiled into an `.apk` yet. Open the folder in **Unity 6 (6000.0.32f1 or newer)** with **Android Build Support** and **Universal Render Pipeline (URP)** to build and test on device.

## Quick Start (Unity Editor)

1. Open **Unity Hub** → **Add project from disk** → select this `MeltMe3D` folder.
2. When prompted, confirm **Unity 6 LTS** (URP 17.x) and let packages resolve.
3. In **URP Asset** settings (`Project Settings → Graphics → URP Asset`):
   - Enable **Opaque Texture** (required for real-time screen-space ice refraction in `MeltMe/HyperIceURP`).
   - Enable **Soft Shadows** and set **Depth Texture** on.
4. Click the top menu bar:
   **`MELT ME! → Build Playable Kitchen Level`**
   This creates and saves `Assets/Scenes/Level01_Kitchen.unity` with the countertop track, lighting, hyperrealistic ice cube, wet-trail pool, stove burner heat zones, sunlight patch, frost pickups, coins, moving hazard, cold-pad checkpoint, narrow gap gate, freezer finish line, managers, and full UI Canvas.
5. Press **Play** (use mouse drag or **WASD / Arrow keys** in the Editor; one-finger drag on Android).

## Android Build Settings

- **Platform:** Android (ARM64, IL2CPP)
- **Graphics API:** OpenGLES3 / Vulkan
- **Target Frame Rate:** 60 FPS (managed automatically by `AdaptiveQualityManager`)
- **Orientation:** Portrait (UI reference resolution `1080×1920`)

## Project Structure

- `Assets/Shaders/`
  - `HyperIceURP.shader` — Refraction distortion, Fresnel rim, Beer-Lambert absorption, procedural parallax internal bubbles, condensation ripples, heat warning glow, frost coverage, and subtle vertex melt rounding.
  - `WetTrailURP.shader` — Glossy fading water puddles with meniscus specular highlight.
- `Assets/Scripts/Core/`
  - `GameManager.cs` — Game state machine, checkpoints, rewards, victory/gameover flow.
  - `SaveSystem.cs` — JSON `PlayerPrefs` save data (coins, skins, unlocked levels, best times, quality tier, daily challenge).
  - `AdaptiveQualityManager.cs` — Runtime FPS sampling with automatic Low/Balanced/Ultra60 scaling.
  - `AudioManager.cs` — Procedural fallback SFX + looping slide & heat sizzle hooks.
- `Assets/Scripts/Player/`
  - `IceCubeController.cs` — One-finger drag touch controls + Editor mouse/WASD, physics sliding, momentum, haptics.
  - `IceMeltSystem.cs` — Dynamic shrinking, heat multipliers, sunlight raycast check, wet trail spawning, frost restore, particle hooks.
  - `CinematicCamera.cs` — Smooth velocity look-ahead follow camera, impact shake, menu/victory orbit.
- `Assets/Scripts/Environment/`
  - `HeatZone.cs`, `FrostPickup.cs`, `CoinPickup.cs`, `NarrowGapGate.cs`, `HazardObstacle.cs`, `CheckpointZone.cs`, `FreezerFinishZone.cs`, `WetTrailPool.cs`
- `Assets/Scripts/UI/`
  - `UIManager.cs`, `SkinData.cs` (5 unlockable skins)
- `Assets/Scripts/Monetization/`
  - `MonetizationHooks.cs` (Google AdMob & Play Billing integration points)
- `Assets/Scripts/Editor/`
  - `KitchenLevelBuilder.cs` (one-click scene generator)

## Roadmap for Levels 2–5

1. **Level 1 (Built):** Kitchen Countertop (stove burners, sunlight patch, sliding hot pan, narrow gap, freezer).
2. **Level 2:** Dining Table (hot soup bowls, coffee steam, napkin ramps).
3. **Level 3:** Bathroom (steaming puddles, wet slick floors, hairdryer heat blasts).
4. **Level 4:** Sun-Heated Car Interior (sunbeam timing, dashboard slopes, AC cold vents).
5. **Level 5:** Restaurant Kitchen (open flames, steam vents, fast sliding pans, multi-gate finale).

## Frostglass polish & reliability review
- The playable WebGL game and Android WebView asset use the same `index.html`. Run the web version with `python -m http.server 8000`, then open `http://localhost:8000/web-playable/`; the Android wrapper continues to load its bundled copy offline.
- Frostglass HUD labels remaining ice, heat and route progress; route strips improve track readability, UI focus/touch affordances and disabled states are explicit, and the pause screen includes reduced motion. The compact interface scales to portrait screens and keeps the track available for direct drag.
- Ice Locker shows all skins with explicit earned-coin prices and equips/unlocks selected skins. Insufficient-coin and already-equipped states are clear; there are no paid transactions.
- The player has one free revive per run in the web build. Repeat deaths/revives and retrying an already discovered secret cannot pay the same coins twice. Pan hits have a cooldown, blowing hazards heat the ice as intended, gates cannot be bypassed through their support pillars, and hazards do not advance while paused.
- Save migration, input cleanup (including focus loss), WebGL error handling and level/particle resource disposal improve resilience. The Unity source's revive guard and reward accounting are corrected separately; no Unity APK was built here.

### Local tests
```bash
npm install --no-save @napi-rs/canvas
node tests/logic.mjs
python -m pip install playwright
python -m playwright install chromium --only-shell
python tests/smoke.py . /tmp/melt-screens
```

The first command sequence runs the simulated-renderer logic regression test with real Three.js scene math. The second runs offline Chromium end-to-end UI checks across both web and bundled Android HTML entries; it does not emulate Android's native WebView or Unity. A native device build and visual/performance playtest are still required before store submission. No CI, deployment or monetization configuration changed.

## Final Frostglass release candidate (2.2.0)

- Glacial badge, next-expedition briefing, clearer compact HUD, premium restrained screen transitions and locker preview with earned-coin feedback. The original Frostglass progression and gameplay remain intact.
- Rounded 3D ice geometry with bevel normals; low graphics disables expensive screen-space transmission and limits cosmetic particles. Static reduced-motion/menu and paused views avoid redundant renders, while playing keeps full animation-frame simulation. Device-wide reduced-motion preferences remain effective even if the app toggle is set to Full.
- HUD writes update only when displayed values change, storage failures are communicated, personal bests are highlighted, and WebGL loss pauses play until context recovery. Native Back and suspend events route into game state; the offline wrapper rejects non-local URLs and unbundled paths.
- Android candidate keeps `com.meltme.game3d`, `MELT ME! 3D`, minSdk 24 and targetSdk 35; versionCode 4 / versionName 2.2.0 supersedes the verified original 2.0.0/code2 and previous debug candidate 2.1.0-debug/code3. The web/Android wrapper and Unity project are distinct; Unity source remains uncompiled.
- Existing release-signer identity must be verified against the installed/store APK before signing an update. This source pass neither contains nor creates production keys, passwords, signed outputs or published releases. Do not create a replacement key and claim it matches. The final package remains an update candidate until release signing and real Android-device QA pass.

### Final local QA

Run `node tests/logic.mjs`, then `CHROMIUM_PATH=/path/to/chromium python tests/smoke.py . /tmp/melt-screens` and `AXE_PATH=/path/to/axe.min.js CHROMIUM_PATH=/path/to/chromium python tests/accessibility.py . /tmp/melt-accessibility`. Tests use the locally served real web entry or Android-bundled HTML; no outside requests. Browser results do not prove native WebView rendering, hardware touch, packaging, certificate identity, or a store-ready release. The axe scan covers selected WCAG A/AA automated rules on four screens; manual contrast, motor and screen-reader testing is still needed.
