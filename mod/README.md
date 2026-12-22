# MiG-29 Fulcrum for Nuclear Option (v0.9.7)

A flyable MiG-29 (9.12) with its own flight model, R-27R / R-27T / R-73 / R-60M missiles, the GSh-30-1 cannon, droppable fuel
tanks, flares and chaff, airbrakes, a brake chute, intake FOD doors, working canopy and gear doors, working rear-view mirrors,
its own damage model and damage display, two team liveries for each side with weathered versions (nine more on the Steam
Workshop), an IRST and helmet sight, HUD aiming cues and loading screens.

## Install
1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx) into the Nuclear Option folder.
2. Install [Blueprinter](https://github.com/nikkorap/NOBlueprinter-Releases) (2.2.0 or newer) into `BepInEx/plugins`.
3. Put `MiG-29 Fulcrum_0.9.7.nobp` and `MiG29Instruments.dll` (both in `MiG-29-Fulcrum_0.9.7.zip`) in
   `BepInEx/plugins/MiG-29_Fulcrum/`, or install the mod with a NOMNOM mod manager such as NOMM.
   Remove older `MiG-29 Fulcrum_*.nobp` (or `MiG-29.Fulcrum_*.nobp`) files. The DLL makes the cockpit instruments work, gives the drop tanks their fuel and
   works the brake chute, intake doors, nozzles and gear path; without it the MiG still flies, with the gauges parked, the drop
   tanks empty, no brake chute and the intake doors always open.
4. Optional: [NO Mirrors](https://github.com/IornMan1213/NuclearOption-Mirrors) makes the three rear-view mirrors reflect.

The MiG-29 appears in medium hangars, shelters and revetments on land bases, in the Hyperion carrier's hangars, and in the
Encyclopedia.
Multiplayer: everyone needs the same mod set (Blueprinter checks this).

## New in 0.9.6
Each can be switched or re-keyed in Configuration Manager (F1), under the section named in brackets.
- **OEPS-29 IRST** (Weapons > OEPS-29 IRST): the ball in front of the windscreen finds aircraft by their heat, about 15 km
  head-on and 25 km from behind, within 60 degrees of the nose, without the radar. What it finds becomes a target you can
  select, and with your radar off you can fight with R-73s and R-27Ts without setting off anyone's radar warning.
- **Shchel-3UM helmet sight** (Weapons > Helmet sight key, Ctrl+H): with a heat-seeking missile selected, the aircraft you look
  at becomes your target, up to 45 degrees off the nose.
- **HUD readouts** (HUD): how long your fuel lasts at the present burn, the fuel left in the drop tanks (TANKS EMPTY when dry),
  and the R-27R hold-the-lock cue on the glass. They show on the flat HUD too.
- **Gunsight** (Weapons > Gunsight): with the gun selected and a target within 2.5 km, a ring where to put it.
- **Bombing and rocket cue** (Weapons > Bombing and rocket cue): a mark on the ground where an unguided bomb or rocket lands if
  released now.
- **BEAM cue** (Countermeasures > Beam cue): while a radar missile tracks you and you fly side-on to it, the HUD says BEAM:
  chaff works now.
- **SPO-15 tones** (Cockpit > SPO-15 sound volume, 0 = off): a chirp for a new radar, a beep while locked, a warble for a launch.
- **Start-up text** (Cockpit > MiG start-up text, Start-up text in Russian): a cold start runs the MiG's own system checks.
- **RD-33 smoke and shock diamonds** (Looks): a thin trail at military power, bright rings in the afterburner plume low down.
- **One engine out** (Flight > Asymmetric thrust): each engine pushes from its own nozzle, so losing one yaws the jet.
- **Overwing louvres** (Looks > Overwing louvres): they open on the ground while the intake doors are shut.
- **Ladder and covers** (Looks > Ladder and covers when parked): parked with the engines off, a boarding ladder, red intake
  covers and nozzle covers.
- **Worn liveries**: a weathered version of the grey and of each team scheme.
- **Taiga Arsenal presets**: with Taiga Arsenal installed, the hangar offers SEAD, anti-ship, precision strike, long-range CAP and
  rocket attack presets.
- **Russian text** (Cockpit > Russian text): the description and loading tips in Russian. Off by default.

## Features
- **Flight model** tuned offline against published MiG-29 data with a re-implementation of the game's aerodynamics:
  ~1,530 km/h at sea level, Mach 2.24 at 13 km, ~210 km/h stall, ~28 deg/s instantaneous and ~19-20 deg/s sustained turn,
  9 g limit. RD-33 engines (52 kN dry / ~90 kN wet in game, no thrust vectoring), 3.7 t internal fuel, 11.5 t empty.
  Radar cross-section of a conventional fighter (radar size 0.2 clean, about the real jet's 5 m²; stores add to it).
- **Cobra button**: **Ctrl+C** turns Stability Assist (the pitch, g and angle-of-attack limiters) off for a Cobra or another
  post-stall move. They come back on by themselves once the nose is down again or the jet is slower than 140 km/h, after 4
  seconds at most; press the key again to end it early. A short tone marks both. Works below about 630 km/h. Key, time and tone
  can be changed in Configuration Manager (MiG-29 Instruments > Flight), including to a joystick button (`JoystickButton5` for
  any controller, `Joystick1Button5` for the first one). The plugin's keys do nothing while you type in chat.
  Flat all-moving stabilators (pitch + differential roll), rudders, ailerons and flaps all move physically.
- **Weapons**
  - R-27R (AA-10 Alamo-A): semi-active radar, two-stage motor, ~50 km. Keep your radar locked on the target until impact.
  - R-27T (AA-10 Alamo-B): infrared, fire-and-forget, ~30 km. The seeker must lock before launch.
  - R-73 (AA-11 Archer): all-aspect infrared, thrust vectoring, 45 deg off-boresight.
  - R-60M (AA-8 Aphid): light, agile infrared missile, ~8 km.
  - GSh-30-1: 30 mm cannon in the left wing root, 150 rounds at ~1,650 rpm. Fire short bursts.
  - Three pylons per wing, on launchers modelled after the real APU-73, APU-60 and AKU-470, with every missile pointing along
    the fuselage: inner (R-27R / R-27T / R-73 / R-60M / PTB-1150 tank, plus base-game missiles, bombs, racks, rocket and gun
    pods, jammers and the GPO-N), middle (R-73 / R-60M and the lighter base-game stores, single stores only), outer (R-73 /
    R-60M, short-range AAMs, AGM-48, a rocket pod, ECM, smoke and flare pods); and a centreline station under the belly for the
    PTB-1500 tank, bombs, nuclear bombs, the gun pod and jamming pods.
  - Weapon modders: see `WEAPON_MODS.md` in the source repository to make your weapons selectable on the MiG.
  - Default loadout: gun, 2x R-27R, 4x R-73. Preset loadouts (also used by AI MiGs): air superiority, long-range CAP
    (PTB-1500 / R-27R / R-73), dogfight (R-27T / R-73 / R-60M), strike (FAB-500 / rockets / R-73), ferry (three tanks / R-73).
- **Drop tanks**: PTB-1500 centreline tank (1,500 L, ~1,180 kg of fuel) and PTB-1150 wing tanks (1,150 L, ~905 kg each).
  Their fuel is used first: the internal tanks stay full until the drop tanks run dry, and the aircraft's weight follows
  the fuel. Drop them by selecting them and firing (one per press), or all at once with **Ctrl+J** (blocked with the gear
  down). The **ПТБ** caution light comes on when the tanks you carry are empty. AI MiGs drop theirs when empty.
- **Countermeasures** from the MiG-29's own BVP-30-26M dispensers on top of the tail booms, firing upward: 90 IR flares and
  90 radar chaff cartridges, plus the Radar ECM jammer. Cycle countermeasures to choose. The **Wingtips** station takes a pod on
  each wing tip with 60 more: flares, chaff, or 30 of each, added to the jet's own while the pods are on. Optional separate **Flares** and **Chaff**
  keys (keyboard or HOTAS buttons, unbound by default) are in the Configuration Manager under Countermeasures.
  Chaff decoys radar-guided missiles (active and semi-active). It works best when the missile sees you side-on (beam it) and
  is close, so pop it as you turn across the missile's path.
- **Airbrakes**: the upper and lower speed-brake panels on the tail between the engines open with the throttle at idle (the
  HUD throttle's bottom detent), as on the game's other fighters.
- **Brake chute**: after touchdown, with the throttle at idle above ~110 km/h, the cross-shaped chute streams from its housing at
  the tip of the tail and slows the landing roll; it is dropped below ~30 km/h, or if you open the throttle to go around.
- **Intake FOD doors**: on the ground with the engines running, below 200 km/h, the doors in the intake ducts close to keep debris
  out (the ПЗУ light is on); they open on the take-off roll.
- **Airframe**: canopy opens from its rear hinge on the ground and ejects with the seat; nose and main gear doors open with
  the gear, and the main legs fold into the wing roots along the real path; the RD-33 nozzles open and close with power; parts
  break off and show scorch damage; hitboxes are the KR-67 part colliders scaled to the MiG.
- **Cockpit** modelled from scratch: turquoise MiG-29 instrument panel with Russian-marked gauges, HUD, side consoles with real
  3D toggles and knobs, circuit-breaker panels, twin throttles, centre stick, a K-36DM seat with harness, the windscreen bow with
  three rear-view mirrors (working, with the [NO Mirrors](https://github.com/IornMan1213/NuclearOption-Mirrors) plugin; Ctrl+M folds them), and the equipment bay behind the seat. The tactical display is built into the panel as the radar screen.
- **Every instrument works**: 20 needles, a rolling attitude ball, a turning compass card, a 24-light caution panel, the SPO-15
  radar warning receiver and gear lights, all driven by the aircraft's real state (see below).
- **Cockpit damage display** and map icon drawn from the MiG itself.
- **Liveries**: two for each side, each offered only at that side's airbases: BDF Coastal 07 and BDF Woodland 22, PALA Desert
  315 and PALA Night 513. Nine more for either side are on the Steam Workshop (links in the README).
- **Mission**: Operation Fulcrum (SEAD) by @calensk.11, in the game's Missions tab.
- Four loading screens.

## Cockpit instruments
Every dial and light works (with `MiG29Instruments.dll` installed) and reads the aircraft's real state:

| Instrument | Where | What it shows |
|---|---|---|
| Airspeed / Mach (КМ/Ч, M) | centre, top left | indicated airspeed, 0-1,600 km/h (white); Mach number on the inner yellow scale |
| Attitude indicator (ball) | centre, top | pitch and bank on a real rolling ball; the orange symbol is your aircraft |
| AoA / G (α, n) | centre, top right | angle of attack (yellow, red above 25 deg) and load factor in g (white) |
| Altimeter (ВД-30) | centre, middle left | barometric altitude: long hand hundreds of metres, short hand thousands |
| HSI compass | centre, bottom | heading on a turning compass card |
| Vertical speed (М/С) | centre, middle right | climb / descent rate, up to 300 m/s |
| Radar altimeter (РВ) | centre, bottom left | height above the ground, 0-1,500 m |
| Clock (АЧС-1) | centre, bottom right | mission time of day |
| RWR (SPO-15) | left panel, top | radar warning: sector lamps show where a radar is painting you from, the bar shows its strength, the letter its type (П fighter, З long-range SAM, Н short-range SAM, О ship); sectors flash for an incoming missile |
| Gear lights (ШАССИ) | left panel | green = down and locked, red = moving |
| Cabin altitude, oxygen | left panel, bottom | cabin pressure altitude; oxygen pressure, falling slowly in flight |
| Tachometers (ОБ/МИН %) | right panel | left (white) and right (yellow) engine RPM, ~70 % at idle, 100 % at full power |
| Exhaust temperature (t°C) | right panel | left / right engine EGT; rises with power, +60 deg C in afterburner, pegs in a fire |
| Fuel (ТОПЛИВО) | right panel, bottom | fuel remaining, kg |
| Hydraulics (ГИДРО) | right panel, bottom | hydraulic pressure from the engine pumps; bleeds down with both engines out |
| Radar screen | right panel, top | the game's tactical display |

Caution panel (right, bottom): ПОЖАР Л/П engine fire, ОПАСН ВЫС low altitude with gear up and descending, ВЫХОД α angle of attack
over 24 deg, ПЕРЕГРУЗ over-g, РАКЕТА missile inbound, ОСТАТОК fuel below 25 %, РЕЗЕРВ fuel below 10 %, ГЕН Л/П generator off (engine
below 40 %), ГИДРО low hydraulics, ЗАХВАТ radar lock on you (a SAM, ship or enemy fighter targeting you), НАСОС fuel pump (an engine off), МАСЛО / ВИБРАЦ engine damage,
ФОНАРЬ canopy open, ШАССИ gear moving or still up when low and slow, СКОРОСТЬ overspeed, ПТБ drop tanks carried but empty,
ЩИТКИ flaps down, ТОРМОЗ brakes on, ПЗУ intake guards closed (on the ground), ФОРСАЖ afterburner, ПРОВЕРЬ master caution.
The rudder pedals move with your rudder input and the gear lever with the gear. At night the panel and consoles are lit
(brightness: `BepInEx/config/iornman.mig29.instruments.cfg`, `Night panel lighting`, 0 = off; the same file has the
drop-tank `Jettison key` and `Drop empty tanks automatically`).

**Cockpit setups:** layouts made in the [Cockpit Editor](https://github.com/IornMan1213/CockpitEditor/releases/latest)
(`.cpit` files) go in the `Cockpits` folder next to the DLL. Pick one in Configuration Manager (MiG-29 Instruments > Cockpit >
Cockpit layout) or cycle them with the "Next cockpit layout key". A file that cannot be used falls back to the default
cockpit, and the log says why.

## Troubleshooting
- **The MiG-29 isn't in the aircraft list.** It spawns from medium hangars, shelters and revetments on land bases, and from the
  Hyperion carrier's hangars.
  Check that `BepInEx/LogOutput.log` has the line `Loaded mig29 x.y.z`, and that only one MiG-29 `.nobp` is installed
  (look for both `MiG-29 Fulcrum_*.nobp` and `MiG-29.Fulcrum_*.nobp`: older bare downloads from GitHub had a dot in the name).
- **Can't join a multiplayer server.** Every player needs the same mod set and the same MiG-29 version; Blueprinter compares
  them when you join.
- **R-27R misses.** It's semi-active: keep the target locked on your radar until impact. A line under the crosshair counts down to impact while it guides and tells you if the lock is lost. For fire-and-forget at medium range,
  use the R-27T (infrared; lock its seeker before launch).
- **The gun runs dry fast.** The GSh-30-1 has 150 rounds, about five and a half seconds of fire. Short bursts.
- **Drop tanks don't feed fuel / Ctrl+J does nothing / no brake chute.** These come from `MiG29Instruments.dll`; check it is
  installed (below). The chute needs the throttle at idle after touchdown, and is used once per landing.
  Tanks can't be released with the gear down.
- **Gauges don't move.** `MiG29Instruments.dll` must be in `BepInEx/plugins` (next to the .nobp is fine);
  `BepInEx/LogOutput.log` then shows `MiG-29 instruments on MiG29`.
- **"2 copies of the mod are installed" or "the mod is x but MiG29Instruments.dll is y".** The plugin found more than one MiG-29
  `.nobp` in `BepInEx/plugins`, or a `.nobp` and DLL from different releases. `BepInEx/LogOutput.log` lists the files; keep one
  `.nobp` and the DLL from the same zip.
- **Something else.** [Open an issue](https://github.com/IornMan1213/MiG29-NuclearOption/issues/new/choose) with your mod version
  and the `Exception` lines from `%USERPROFILE%\AppData\LocalLow\Shockfront\NuclearOption\Player.log`.

## Known limitations
- Flight model was tuned and verified offline; report handling issues with your controls and speed/altitude.
- Nuclear Option has no supersonic drag rise, so drag is tuned to hit the real top speeds; as a result subsonic climb
  (~210 m/s at sea level) and acceleration are somewhat below the real MiG's.

## Links
- Project page: https://iornman1213.github.io/MiG29-NuclearOption/
- Source, releases and issues: https://github.com/IornMan1213/MiG29-NuclearOption
- Cockpit Editor (make your own cockpit): https://github.com/IornMan1213/CockpitEditor

## Credits
- MiG-29 3D model: "MiG-29 - Fighter Jet - Free" by **bohmerang** (https://sketchfab.com/3d-models/mig-29-fighter-jet-free-0a21787096244220b246ec8747e7b09c),
  licensed CC BY-NC-SA 4.0 (https://creativecommons.org/licenses/by-nc-sa/4.0/). Converted and modified for this mod; this mod file is
  distributed under the same licence: free, non-commercial, credit required.
- Missile, launcher and drop-tank models, flight model, tooling: made for this mod.
- Built on the KR-67 Ifrit's systems from Nuclear Option (Shockfront), loaded with Blueprinter by nikkorap.
- Built with AI assistance (Claude).
