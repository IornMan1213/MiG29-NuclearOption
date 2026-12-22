# MiG-29 Fulcrum for Nuclear Option

[![Latest release](https://img.shields.io/github/v/release/IornMan1213/MiG29-NuclearOption?include_prereleases&label=release)](https://github.com/IornMan1213/MiG29-NuclearOption/releases)
[![Downloads](https://img.shields.io/github/downloads/IornMan1213/MiG29-NuclearOption/total?label=downloads)](https://github.com/IornMan1213/MiG29-NuclearOption/releases)
[![Nuclear Option 0.35](https://img.shields.io/badge/Nuclear%20Option-0.35%20Cold%20Front-red)](https://store.steampowered.com/app/2168680/Nuclear_Option/)
[![Blueprinter 2.2.0+](https://img.shields.io/badge/Blueprinter-2.2.0%2B-orange)](https://github.com/nikkorap/NOBlueprinter-Releases)
[![Licence: code MIT, model CC BY-NC-SA 4.0](https://img.shields.io/badge/licence-MIT%20%2B%20CC%20BY--NC--SA%204.0-blue)](#licence)

A flyable **MiG-29 (9.12)** for [Nuclear Option](https://store.steampowered.com/app/2168680/Nuclear_Option/): its own flight model
tuned to real-world data, a cockpit modelled from scratch where every instrument works, its own missiles, cannon, drop tanks and
countermeasures, and a damage model that breaks apart like a MiG-29.

**[Download](https://github.com/IornMan1213/MiG29-NuclearOption/releases/latest) · [Project page](https://iornman1213.github.io/MiG29-NuclearOption/) · [Changelog](CHANGELOG.md) · [Report an issue](https://github.com/IornMan1213/MiG29-NuclearOption/issues/new/choose)**

![MiG-29 banking](docs/img/hero_bank.jpg)

**0.9.7** is a hotfix: the nose-gear bay and doors, the boarding ladder, the louvres, cockpit lettering, the HUD engine readouts,
the night panel light and more. See the [changelog](CHANGELOG.md).

## New in 0.9.6

Ready for Nuclear Option 0.35 (Cold Front), plus:

- **OEPS-29 IRST** that finds aircraft by their heat without the radar, and the **Shchel-3UM helmet sight** (Ctrl+H) for
  off-boresight R-73 shots
- **HUD cues**: fuel time left, drop tank fuel, the R-27R hold-the-lock cue, a gunsight lead ring, a bombing and rocket cue, and a
  BEAM cue for chaff
- **SPO-15 tones**: a chirp for a new radar, a beep while locked, a warble for a missile launch
- **RD-33 smoke** at military power, **shock diamonds** in full afterburner, and a dead engine that yaws the jet
- **Overwing louvres** that open on the ground, and a **boarding ladder and covers** when parked
- **Worn liveries**: a weathered version of every team scheme
- **Taiga Arsenal presets** in the hangar when [Taiga Arsenal](https://github.com/IornMan1213/TaigaArsenal-NuclearOption) is installed
- Optional **Russian** description and loading tips

The full list is in the [changelog](CHANGELOG.md).

## Install

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx) into the Nuclear Option folder.
2. Install [Blueprinter](https://github.com/nikkorap/NOBlueprinter-Releases) 2.2.0 or newer into `BepInEx/plugins`.
3. Install the MiG-29 with a mod manager that uses [NOMNOM](https://github.com/KopterBuzz/NOMNOM) (NOMM, for example), or by hand:
   download `MiG-29-Fulcrum_x.y.z.zip` from the [latest release](https://github.com/IornMan1213/MiG29-NuclearOption/releases/latest)
   and put everything in it in `BepInEx/plugins/MiG-29_Fulcrum/`. Delete any older MiG-29 `.nobp` first.

`MiG29Instruments.dll` makes the cockpit instruments work, feeds the drop tanks' fuel and drives the brake chute, intake doors,
nozzles and the new features above. Every player in a multiplayer server needs the same version.

Optional: [NO Mirrors](https://github.com/IornMan1213/NuclearOption-Mirrors) makes the three rear-view mirrors reflect, and
[Configuration Manager](https://github.com/BepInEx/BepInEx.ConfigurationManager) (F1 in game) changes the mod's settings and keys.

**On Linux**, the game runs natively since 0.35: set its Steam launch options to `./run_bepinex.sh %command%`.

The MiG-29 spawns from medium hangars, shelters and revetments on land bases and from the Hyperion carrier's hangars.
[mod/README.md](mod/README.md) has the full feature list, every cockpit instrument, troubleshooting and known limitations.

## What it has

| | |
|---|---|
| **Flight model** | Tuned offline against published MiG-29 data: ~1,530 km/h at sea level, Mach 2.24 at altitude, 9 g, ~28 deg/s instantaneous turn. Ctrl+C turns the limiters off for a Cobra. |
| **Cockpit** | Modelled from scratch: 20 working needles, a rolling attitude ball, HSI, a 24-light caution panel, the SPO-15 radar warning receiver, a start-up sequence, night lighting. Rearrange it with the [Cockpit Editor](https://github.com/IornMan1213/CockpitEditor). |
| **Weapons** | R-27R, R-27T, R-73 and R-60M missiles built from scratch, the GSh-30-1 cannon, base-game stores on three pylons per wing and a centreline station. [WEAPON_MODS.md](WEAPON_MODS.md) shows weapon modders how to add theirs. |
| **Fuel** | PTB-1500 and PTB-1150 drop tanks whose fuel is used first; Ctrl+J jettisons them. |
| **Countermeasures** | Flares and chaff from the tail-boom dispensers, wingtip pods, chaff programmes, the Radar ECM jammer. |
| **Airframe** | Canopy, gear doors, airbrakes, brake chute, intake FOD doors, moving nozzle petals, its own damage model and damage display. |
| **Liveries** | Two team schemes for each side plus weathered versions, and nine more on the Steam Workshop. |

![In flight: the from-scratch cockpit with working instruments](docs/img/cockpit_flight.jpg)

![The liveries](docs/img/liveries.jpg)

## Liveries on the Steam Workshop

Nine more liveries, made with Shockfront's official livery kit. Subscribe to the ones you want and they appear in the MiG-29's
livery list. Each needs this mod installed.

<details>
<summary>The nine Workshop liveries</summary>

- [Fulcrum Grey](https://steamcommunity.com/sharedfiles/filedetails/?id=3835186135)
- [Fulcrum Desert Tan](https://steamcommunity.com/sharedfiles/filedetails/?id=3835186967)
- [Fulcrum Digital Grey](https://steamcommunity.com/sharedfiles/filedetails/?id=3835187545)
- [Fulcrum Display Blue](https://steamcommunity.com/sharedfiles/filedetails/?id=3835188075)
- [Fulcrum 29+20 Special](https://steamcommunity.com/sharedfiles/filedetails/?id=3835188704)
- [Fulcrum Tricolour Digital 741](https://steamcommunity.com/sharedfiles/filedetails/?id=3835189313)
- [Fulcrum OVT Splinter 917](https://steamcommunity.com/sharedfiles/filedetails/?id=3835189838)
- [Fulcrum White 44](https://steamcommunity.com/sharedfiles/filedetails/?id=3835190309)
- [Fulcrum LII Gromov 84](https://steamcommunity.com/sharedfiles/filedetails/?id=3835190841)

</details>

They are also under the **MiG-29 Fulcrum** tag in the game's Workshop. Made a livery for the MiG-29? Message @iornman1213 on
Discord and it will be added to the list. [liveries/README.md](liveries/README.md) shows how to make one with the official kit.

## Mission: Operation Fulcrum (SEAD)

A SEAD strike against Boscali's radar stations, with fighters sent after you on the way, made by **@calensk.11** on Discord. It is in
the game's **Missions** tab while the mod is installed (`mod/missions` here). Thank you for the mission!

![MiG-29 taking off at dusk on afterburner](docs/img/calensk_dusk_takeoff.jpg)
*Taking off at dusk. Photo by **@calensk.11** on Discord.*

## Building from source

The Sketchfab model and the game's assemblies are **not** in this repository. You need Nuclear Option, the
[Blueprinter Editor](https://github.com/nikkorap) project, Blender 4.2 or newer, Python 3 with `numpy` and `Pillow`, the .NET SDK,
and the [MiG-29 model by bohmerang](https://sketchfab.com/3d-models/mig-29-fighter-jet-free-0a21787096244220b246ec8747e7b09c)
(free download).

- **Unity:** game 0.35 runs on Unity 6000.3.28f1; [tools/unity6/README.md](tools/unity6/README.md) sets up a Unity 6 Blueprinter
  project. The older Unity 2022.3.62f2 project still builds: the plugin fills in what 0.35 changed when the jet loads.
- **Steps:**
  1. Export the model: `blender -b MiG-29.blend --python blender/export_mig29.py -- <project>/MiG29Source`
  2. Prepare the textures: `python tools/prepare_textures.py <sketchfab>/textures <project>/MiG29Source`
  3. Build: `./tools/build_mig29.ps1 -Project <project>` (PowerShell). It copies `unity/MiG29Tools` into the project, generates the
     missiles, flight model, liveries and cockpit, and writes the `.nobp` and `MiG29Instruments.dll` to `<project>/MiG29Build/`.
  4. `-Release -Note "..."` also backs the build up to the `builds` branch; `python tools/gh_release.py <version>` publishes it.
- **On Linux:** run `tools/setup_linux.sh [<project>]` once (apt, dnf or pacman), then build with
  `pwsh tools/build_mig29.ps1 -Project <project>`.

<details>
<summary>More build notes</summary>

- Without the Windows fonts the texture scripts fall back to Liberation Sans and DejaVu Sans Condensed. For byte-identical textures,
  copy `arial.ttf`, `arialbd.ttf` and `bahnschrift.ttf` into `~/.local/share/fonts`.
- `python tools/cockpit_atlas.py <project>/MiG29Source` and
  `blender -b --python blender/cockpit_build.py -- <project>/MiG29Source <preview dir>` rebuild just the cockpit and render previews.
- `python tools/fm_sim.py` checks flight-model changes offline from `tools/fm_config.json` and the part data in
  `tools/aero_reference.json`.

</details>

### Repository layout

| Path | What it is |
|---|---|
| `unity/MiG29Tools/` | Editor scripts that build the mod in the Blueprinter project: clone the KR-67 Ifrit, swap in the MiG model, split it into damage parts, and set up the flight model, weapons, cockpit, liveries and loading screens |
| `unity/MiG29Instruments/` | The BepInEx plugin: cockpit instruments, drop tanks, HUD cues, sensors and effects (`dotnet build` against the installed game) |
| `liveries/` | The livery guide, the MiG builder for Shockfront's livery kit and the texture templates |
| `tools/` | The headless build, the flight-model simulator, the missile and drop-tank generator, the cockpit and livery texture generators |
| `blender/` | The model export, the procedural cockpit and the render scripts |
| `assets/`, `docs/` | Loading screens, and the [project page](https://iornman1213.github.io/MiG29-NuclearOption/) |
| `CHANGELOG.md`, `DEVLOG.md` | What changed in each version, and the development journal with the game internals the build relies on |

## Licence

- **Source code** in this repository: [MIT](LICENSE).
- **The released `.nobp`** contains a converted and modified version of
  ["MiG-29 - Fighter Jet - Free"](https://sketchfab.com/3d-models/mig-29-fighter-jet-free-0a21787096244220b246ec8747e7b09c) by
  **bohmerang**, licensed [CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/). The release is distributed under the
  same licence: free, non-commercial, with credit. Renders of the model in `docs/img/` and `assets/` are covered by it too. See
  [LICENSE-MODEL.md](LICENSE-MODEL.md).
- Nuclear Option is by Shockfront. This is an unofficial fan mod with no affiliation to Shockfront. It uses the game's own KR-67
  systems at runtime through Blueprinter and redistributes no game files.
- This mod was made with the help of AI (Anthropic's Claude), which helped write the code, tools and documentation.
