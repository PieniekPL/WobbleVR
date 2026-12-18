<p align="center">
  <a href="https://buymeacoffee.com/pieniek"><img src="https://img.shields.io/badge/Buy%20me%20a%20coffee-support%20this%20mod-FFDD00?style=for-the-badge&logo=buymeacoffee&logoColor=black" alt="Buy me a coffee"></a>
  <br><b>Like the mod? Support it at <a href="https://buymeacoffee.com/pieniek">buymeacoffee.com/pieniek</a> ☕</b>
</p>

# WobbleVR: Wobbledogs in VR

An unofficial VR mod for [Wobbledogs](https://store.steampowered.com/app/1424330/Wobbledogs/) (Steam). You play as a giant
"dog god": walk around the pens, pick dogs up with your hand, throw them, pet them, and use the game's menus with a laser
pointer. (Yea, ai generated)

🇵🇱 [Instrukcja po polsku](README.pl.md)

- Grab, carry and throw dogs and items with your hand velocity
- Pet dogs with your hand (grip near a dog)
- Laser pointer for all menus, the tablet and in-world buttons (cocoon Hatch/Mutate, etc.)
- Smooth locomotion, snap turn, flying up/down, giant mode (top-down view)
- VR keyboard for text fields (dog names)
- Survives game updates: the mod re-applies its engine patch on every launch

> **Status:** tested on **Linux** (CachyOS, Steam + Proton, Meta Quest 3 through WiVRn). **Windows has not been tested
> yet**, but it uses the standard SteamVR/OpenVR path and is expected to work. Reports are welcome in
> [Issues](../../issues).

---

## Quick install (5 minutes)

1. **Download** [`WobbleVR-v0.1.0.zip`](../../releases/latest) from Releases.
2. **Open the game folder:** in Steam right-click **Wobbledogs** → **Manage** → **Browse local files**.
3. **Extract everything** from the zip into that folder (next to `WobbleDogs.exe`). Say *yes* if asked to merge folders.
4. **Set launch options:** right-click Wobbledogs → **Properties** → **General** → **Launch options**, paste the line for your setup:

   | Your setup | Paste this |
   |---|---|
   | **Windows** (SteamVR, Quest Link, Air Link, Virtual Desktop) | `-vrmode OpenVR` |
   | **Linux + WiVRn** (Quest / Pico) | `WINEDLLOVERRIDES="winhttp=n,b" PRESSURE_VESSEL_FILESYSTEMS_RW=$XDG_RUNTIME_DIR/wivrn/comp_ipc %command% -vrmode OpenVR` |
   | **Linux + SteamVR / ALVR** | `WINEDLLOVERRIDES="winhttp=n,b" %command% -vrmode OpenVR` |

5. **Put on the headset and start VR first** (SteamVR on Windows, WiVRn or SteamVR on Linux), **then press Play** in Steam.

That's it. If something doesn't work, see the detailed steps for [Windows](#windows) or [Linux](#linux-any-distribution) and
[Troubleshooting](#troubleshooting) below.

---

## Requirements

### Hardware

| | Minimum | Recommended |
|---|---|---|
| CPU | Intel Core i5-4590 / AMD Ryzen 5 1500X | Intel Core i5-9600K / AMD Ryzen 5 3600 or better |
| GPU | NVIDIA GTX 1060 6 GB / AMD RX 580 8 GB | NVIDIA RTX 2070 / AMD RX 6700 XT or better |
| RAM | 8 GB | 16 GB |
| Disk | ~2 GB (the game) + 30 MB (the mod) | SSD |
| Headset | Any OpenVR/SteamVR-compatible headset with two motion controllers | Meta Quest 2/3/3S/Pro, Valve Index, Pico 4 |
| Network (wireless headsets) | 5 GHz Wi-Fi router, PC on Ethernet | Wi-Fi 6/6E router, PC on Ethernet |

The flat game itself only needs an Intel HD 4600 and 8 GB RAM. The "minimum" column above is the usual baseline for PC VR,
since the game has to be rendered twice at headset resolution and 72–120 FPS.

### Software

- Wobbledogs from **Steam** (current version).
- **Windows 10/11**: SteamVR.
- **Linux**: Steam with Proton, and a VR runtime that provides OpenVR. Either **WiVRn** (wireless, Quest/Pico) or
  **SteamVR** (Index, Vive, ALVR, …).

---

## Installation (all systems)

1. Download **`WobbleVR-vX.Y.Z.zip`** from the [Releases](../../releases) page.
2. In Steam: right-click **Wobbledogs** → **Manage** → **Browse local files**.
   This opens the folder that contains `WobbleDogs.exe`.
3. Extract the **entire contents** of the zip into that folder, so that `winhttp.dll`, `doorstop_config.ini`,
   `.doorstop_version` and the `BepInEx` folder sit next to `WobbleDogs.exe`.
   The hidden file `.doorstop_version` must be copied too.
4. Set the Steam launch options for your system (see below):
   Wobbledogs → **Properties** → **General** → **Launch options**.
5. Start your VR runtime and connect the headset **first**, then start the game from Steam.

The zip already contains BepInEx 5.4.23 (x64). If you already use BepInEx 5 for other Wobbledogs mods, you only need
`BepInEx/plugins/WobbleVR` and `BepInEx/patchers/WobbleVR`.

---

## Windows

1. Install **SteamVR** (Steam → Library → Tools → SteamVR).
2. Connect your headset to SteamVR:
   - **Valve Index / HTC Vive / Windows Mixed Reality / Pico**: as usual; SteamVR should show the headset and controllers.
   - **Meta Quest**: use **Quest Link / Air Link** (Meta Quest Link app) or **Virtual Desktop** (with *SteamVR* chosen as the
     runtime) or **Steam Link**. In all cases SteamVR must be running.
3. Launch options in Steam:
   ```
   -vrmode OpenVR
   ```
4. Start the game from Steam. Without `-vrmode OpenVR` the game starts flat and the mod stays off.

---

## Linux (any distribution)

The game runs through **Proton** (Steam Play). In Steam: Wobbledogs → Properties → **Compatibility** → enable
*Force the use of a specific Steam Play compatibility tool* and pick **Proton Experimental** or a recent
**GE-Proton**.

The mod is loaded with `winhttp.dll`, so Wine must be told to use it: `WINEDLLOVERRIDES="winhttp=n,b"`.
Without it, the game starts without the mod.

### Option A: WiVRn (Meta Quest, Pico; wireless). Recommended.

1. Install **WiVRn** on the PC:
   - **Any distro (Flatpak):** `flatpak install flathub io.github.wivrn.wivrn`
   - **Arch / CachyOS / Manjaro:** `wivrn-server` and `wivrn-dashboard` from the AUR, e.g. `paru -S wivrn-server wivrn-dashboard`
   - **Fedora, openSUSE, NixOS, Ubuntu/Debian:** see the distribution packages listed on
     [WiVRn's GitHub page](https://github.com/WiVRn/WiVRn).
2. Install the **WiVRn app on the headset** (Meta Horizon Store / from the WiVRn dashboard). Then pair it with the PC.
3. In the WiVRn dashboard, **enable OpenVR compatibility** (xrizer or OpenComposite). Wobbledogs is an OpenVR game and
   will not see the headset without it.
4. Launch options in Steam:
   ```
   WINEDLLOVERRIDES="winhttp=n,b" PRESSURE_VESSEL_FILESYSTEMS_RW=$XDG_RUNTIME_DIR/wivrn/comp_ipc %command% -vrmode OpenVR
   ```
5. Connect the headset in WiVRn first, then start the game from Steam.

**Steam installed as a Flatpak** (`com.valvesoftware.Steam`) needs access to WiVRn's sockets and the OpenVR/OpenXR config:
```
flatpak override --user --filesystem=xdg-run/wivrn:ro --filesystem=xdg-config/openxr:ro --filesystem=xdg-config/openvr:ro com.valvesoftware.Steam
```
If WiVRn is also a Flatpak, add `--filesystem=/var/lib/flatpak/app/io.github.wivrn.wivrn:ro` (system install), or the
same path under `~/.local/share/flatpak` (user install). You can do the same with the
[Flatseal](https://flathub.org/apps/com.github.tchx84.Flatseal) app.

### Option B: SteamVR (Valve Index, HTC Vive, ALVR, …)

1. Install SteamVR from Steam and check that it sees your headset and controllers.
   For a Quest without WiVRn, use [ALVR](https://github.com/alvr-org/ALVR) (it streams into SteamVR).
2. Launch options in Steam:
   ```
   WINEDLLOVERRIDES="winhttp=n,b" %command% -vrmode OpenVR
   ```
3. Start SteamVR, then the game.

### Steam Deck / SteamOS

There is no VR headset support on the Deck itself. On a SteamOS desktop PC follow the Linux steps (Option A or B).

---

## Controls

| Controller | Action |
|---|---|
| Right trigger | Laser = the game's mouse. Hold to grab dogs/items, click menus, tablet and buttons |
| Release trigger while moving | **Throw** with your hand's velocity |
| Right stick up/down (holding something) | Push away / pull closer |
| Right grip (holding something) | Pull it into your hand |
| Right grip near a dog | **Pet with your hand** (hold grip and move your hand over the dog) |
| A | Toggle petting / grabbing for the laser |
| B | Right click (cancel, drop held item in front of you, close windows) |
| Right stick left/right | Snap turn 45° |
| Right stick up/down | Fly up/down |
| Left stick | Walk (hold left trigger to go faster) |
| Left stick click | Re-center the view |
| X | Giant mode (top-down view) |
| Y | Tablet: on your hand → screen in front of you → hidden |
| Menu | Pause / game menu |

Clicking the floor of another pen, or a door arrow, teleports you there. Text fields open a VR keyboard.

## Settings

Edit `BepInEx/config/pl.wobblevr.cfg` in the game folder (created after the first launch):

| Setting | Default | Meaning |
|---|---|---|
| `WorldScale` | 7 | How big you are: 7 = "dog god" (a dog is about 30–40 cm) |
| `GiantScale` | 14 | Your size in giant mode (X) |
| `PlayerHeight` | 1.7 | Your height in metres, used to fix trackers that report the floor at head height |
| `AimPitch` | 0 | Extra downward tilt of the laser in degrees |
| `ThrowMultiplier` | 1.4 | Throw strength |
| `MoveSpeed` | 2.0 | Walking speed |
| `SnapTurnDegrees` | 45 | Snap turn angle |
| `SmoothTurn` | false | Smooth turning instead of snap turn |
| `LeftHanded` | false | Laser in the left hand, tablet in the right |
| `TabletWidth` | 0.42 | Width of the hand tablet in metres |
| `FloatingScreenWidth` | 2.2 | Width of the screen in front of you in metres |
| `RenderScale` | 1.0 | Headset resolution (0.7 = faster, 1.3 = sharper) |
| `DisablePostFx` | true | Turns off depth of field and motion blur (uncomfortable in VR) |
| `VRQuality` | true | VR-friendly quality settings (MSAA, fewer shadows) for a steady frame rate |

---

## Troubleshooting

| Problem | Fix |
|---|---|
| The game starts flat on the monitor | Check `-vrmode OpenVR` in the launch options. Start the VR runtime **before** the game. On Linux, enable OpenVR compatibility in WiVRn. |
| No mod at all (no laser, no `BepInEx/LogOutput.log`) | Linux: `WINEDLLOVERRIDES="winhttp=n,b"` is missing. All systems: `winhttp.dll` / `doorstop_config.ini` / `.doorstop_version` are not next to `WobbleDogs.exe`. |
| Black screen in the headset (Linux + WiVRn) | `PRESSURE_VESSEL_FILESYSTEMS_RW=$XDG_RUNTIME_DIR/wivrn/comp_ipc` is missing, or the Flatpak permissions are not set |
| You are tiny / huge / in the floor | Press the left stick to re-center. Change `PlayerHeight` / `WorldScale` in the config. |
| Stuttering | Lower `RenderScale`. Use 5 GHz Wi-Fi with the PC on a cable. |
| The game was updated by Steam | Nothing to do: the mod re-patches the game files on launch |

When reporting a bug, attach `BepInEx/LogOutput.log` from the game folder.

## Uninstall

Delete `winhttp.dll`, `doorstop_config.ini`, `.doorstop_version` and the `BepInEx` folder from the game folder. Clear the
launch options. Then in Steam: Properties → **Installed Files** → **Verify integrity of game files** (this restores
the original `globalgamemanagers`).

---

## How it works

- **BepInEx 5** loads the plugin (`BepInEx/plugins/WobbleVR/WobbleVR.dll`) into the game (Unity 2019.4, Mono).
- A **preloader patcher** (`BepInEx/patchers/WobbleVR`) adds `OpenVR` to the game's enabled VR devices in
  `globalgamemanagers` before Unity reads it, and puts `openvr_api.dll` next to the game's plugins. This is why
  `-vrmode OpenVR` turns VR on, and why game updates don't break the mod. A backup of the original file is kept as
  `*.wobblevr-orig`.
- The plugin drives the VR camera rig, the controllers (OpenVR input), the laser that acts as the game's mouse, hand
  grabbing/throwing/petting, and patches the game's camera/zoom code that conflicts with head tracking.

## Building from source

Requirements: .NET SDK 6 or newer, and the game installed with BepInEx 5 (from the release zip).

```
# tell the build where the game is (or pass -p:GameDir=... to dotnet build)
cat > local.props <<'EOF'
<Project><PropertyGroup>
  <GameDir>/path/to/steamapps/common/Wobbledogs/Wobbledogs_Windows_64</GameDir>
</PropertyGroup></Project>
EOF
cd src && dotnet build -c Release        # → BepInEx/plugins/WobbleVR/WobbleVR.dll in the game folder
cd ../patcher && dotnet build -c Release # → BepInEx/patchers/WobbleVR/
```

The default `GameDir` is `~/.local/share/Steam/steamapps/common/Wobbledogs/Wobbledogs_Windows_64`.

## Credits and license

- Mod code: MIT license, see [LICENSE](LICENSE).
- [BepInEx](https://github.com/BepInEx/BepInEx) (LGPL-2.1), [HarmonyX](https://github.com/BepInEx/HarmonyX) (MIT) and
  [OpenVR](https://github.com/ValveSoftware/openvr) `openvr_api.dll` (BSD-3-Clause) are included in the release zip under their own licenses.
- Wobbledogs © Animal Uprising / Secret Mode. This is a fan-made mod, not affiliated with or endorsed by the developers.
  No game files are included. You need to own the game on Steam.

If you enjoy the mod, you can [buy me a coffee](https://buymeacoffee.com/pieniek) ☕
