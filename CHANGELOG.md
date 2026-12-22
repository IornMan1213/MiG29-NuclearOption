# Changelog

## 0.9.7 (hotfix)
Fixes from a close look at every part of the jet. Same requirements as 0.9.6: Nuclear Option 0.35 and Blueprinter 2.2.0 or newer.

**Multiplayer:** everyone in a server needs the same version.

**Fixes**

- **Nose-gear bay.** With the gear up you could see the sky through the front of the nose-gear bay and through thin slits along
  the intake walls. The belly is closed now.
- **Nose-gear doors.** Open, the nose-gear doors swung into the intakes. They now open 60 degrees and hang clear of them.
- **Boarding ladder.** The ladder stood too far forward and its hooks went through the windscreen. It now hangs beside the
  cockpit, hooked over the sill.
- **Overwing louvres.** Open, the slats hung far below the skin. They now open half as far.
- **Liveries.** The small yellow "2" and "3" stencils that the mod's liveries inherited from the source model are gone, including
  the one inside the BDF fin badge.
- **Cockpit lettering.** The compass card had east and west swapped; some gauge labels sat under the needle hubs; long caution
  lamp captions ran to the lamp's edges; the start-up screen title showed the game's internal name.
- **Russian start-up checks.** The OK column lines up.
- **Intake covers.** No more streaks across the red covers.
- **On-screen cues.** The cue labels and their shadows scale with the screen size instead of shrinking at 1440p and 4K.
- **Sound.** The SPO-15 and Cobra tones follow the game's volume settings.
- **AI MiGs.** Smoke, nozzles, louvres and the parked kit now work on AI jets too.
- **Fuel time.** The readout shows --:-- when no fuel is burning instead of a stale time.
- **Hold-the-lock cue.** Works with every semi-active missile the MiG fires (Taiga Arsenal's R-27ER too), not only the R-27R.
- **Log.** The mod no longer writes a line about other mods' aircraft.
- **HUD engine readouts.** The HUD's engine panel (RPM, throttle, FAILED, DAMAGED) never found the MiG's engines, so an engine
  failure showed nothing there. It works now.
- **Smoke trail.** Each RD-33's smoke follows its own engine: a dead engine no longer smokes.
- **Night cockpit.** The panel light no longer makes a white glare over the middle of the panel at night.
- **Gun range readout.** With the gun selected and the target out of range, GUN and the distance sit below the game's gun cross
  instead of on it.

## 0.9.6
**Nuclear Option 0.35 (Cold Front).** Needs game version 0.35 and Blueprinter 2.2.0 or newer. Older versions of this mod do not work
on 0.35, and this one does not work on 0.34.

**Multiplayer:** everyone in a server needs the same version.

**New**

- **HUD readouts.** The HUD shows how long your fuel lasts at the present burn, and while drop tanks hang, the fuel left in them
  (TANKS EMPTY once they are dry). Both work on the flat HUD too.
- **R-27R lock cue on the glass.** After an R-27R launch the "hold the lock" line sits on the HUD itself.
- **MiG start-up text.** A cold start runs the MiG-29's own checks on the radar screen (RD-33s, N019, IRST, SPO-15), in English or
  Russian.
- **Gunsight.** With the gun selected and a target within 2.5 km, a lead ring shows where to put it so a burst fired now meets it.
- **Bombing and rocket cue.** With an unguided bomb or rocket selected (Taiga Arsenal's FAB, OFAB, ODAB, BetAB, ZAB and cluster
  bombs, S-5 to S-25 rockets), a mark shows where it lands if released now.
- **Beam cue.** While a radar missile tracks you and you fly within 15 degrees of side-on to it, the HUD says BEAM: chaff works
  now.
- **Radar warning tones.** A chirp for a new radar, a beep while locked and a warble for a missile (Cockpit > SPO-15 sound volume,
  0 = silent).
- **OEPS-29 IRST.** Finds aircraft by their heat without the radar: about 15 km head-on, 25 km from behind, within 60 degrees of
  the nose.
- **Shchel-3UM helmet sight.** Ctrl+H with a heat-seeker selected makes the aircraft you are looking at your target, for off-boresight
  R-73 shots.
- **RD-33 smoke trail.** The 9.12's early RD-33s smoke at military power: a thin dark trail that clears in afterburner and thins
  with height.
- **Shock diamonds.** Bright rings in the afterburner plume at full burner, low down.
- **One engine out.** Each RD-33 pushes from its own nozzle, so losing one yaws the jet.
- **Overwing louvres.** With the intake doors shut on the ground, the louvre slats on top of the wing roots open inward, and close
  flush with the skin.
- **Parked kit.** Parked with the engines off: a boarding ladder, red intake covers and nozzle covers with streamers (Looks > Ladder and covers
  when parked).
- **Worn liveries.** A weathered version of the grey and of each team scheme: exhaust soot, gun gas, grime streaks and faded
  panels.
- **Taiga Arsenal presets.** With Taiga Arsenal installed, the hangar offers SEAD, anti-ship, precision strike, long-range CAP and
  rocket attack presets.
- **Russian text (optional).** Cockpit > Russian text shows the description and the loading tips in Russian. Off by default.

**Fixed**

- **Engines and sound.** The game rebuilt its jet sounds. The MiG's engines, afterburners and the air rushing past now use them,
  and no longer throw errors on every frame.
- **Solid wings.** The game now makes bending wings of joints like ours, so every part of the MiG sagged and flapped. They are rigid
  again.
- **Loadouts.** The game has a new loadout format; the hangar presets and the default loadout are filled in again.
- **Heat-seeking missiles.** The R-73, R-27T and R-60M keep their resistance to flares, and like the game's own missile they now get
  harder to decoy from 5 seconds after launch. Their fuse is a little less exact at very high closing speeds, as the game's is.
- **The 3D HUD.** "Hide flight HUD" also works on the game's new 3D HUD, and the KR-67's extra readouts on it are there.
- **Damage and effects.** Bullet hits, the gun's hits on the ground and on concrete, a dropped tank's impact and the inner canopy
  glass use the effects and materials that replaced the old ones.
- **Start-up.** On the ground the MiG now starts cold like the game's own jets: the HUD is off and the radar screen waits for the
  throttle, then runs through its checks.
- **Terrain warning.** The spoken "terrain" warning works.
- **The gun no longer goes with the nose cone.** It sat in the cockpit section but was attached to the nose cone, so losing only the
  nose cone stopped it firing.
- **A clean nose gear well.** The model's own well walls sat on the bay walls added later, and the two flickered over each
  other: patches of the paint scheme over the bay panels. The old walls are gone.

## 0.9.5 (Update 9.5)
**A MiG-29 damage model.** The MiG now takes damage and breaks apart as a MiG-29, not as a reskinned KR-67.

**Multiplayer:** the damage parts changed, so players on this version and on 0.9.4 cannot fly together. Everyone in a server
needs the same version.

- **Dropping an empty drop tank no longer destroys the jet.** Once a tank had fed most of its fuel into the internal tanks (for
  example after a while in flight with the internal tanks half full), releasing it threw the jet away at once, and could push
  nearby boats and aircraft. The game took the full tank's weight off a fuselage part that no longer carried it. The fuel weight
  now goes back on the pylon just before release, so only the tank that is really there leaves. Thanks to SaWools for the report
  and the loadout that reproduced it.
- **The centreline drop tank no longer knocks the tail cone loose.** The PTB-1500's tail reached a few centimetres into the
  tail cone's hitbox, and on spawning the game pushed the two apart hard enough to break the tail cone's joint before the jet
  had moved. The tail cone then hung on its nozzles alone. The tank now clears it.
- **Missiles no longer strip a whole side off as easily.** A missile's blast reaches each part in a straight line, and anything in
  the way shields it. The MiG's booms, fins, LERX, intakes and wing panels stick out to the side with nothing in front of them,
  so a near miss from the side took them all at once. They now stand up to blast half again as well, and the blast now reaches
  each part at its inboard side, so it has to get through the parts further out first. In tests, a burst 7 m to the side takes
  7 parts instead of 11 (that wing, its control surfaces and the fin; the boom, LERX, intake and nose stay on), and one 5 m out
  takes 7 instead of about 14. Ailerons, flaps and stabilators can now be damaged by blast too; before, it missed them.
  Blast damage is worked out by the host, so this applies when the host has this version.
- **The intakes run all the way to the engines.** Looking into an intake you now see down the duct to the RD-33's fan face, as
  on the stock jets whose ducts reach their engines, instead of a black panel half a metre inside the lip. The duct darkens toward
  the back and takes no livery paint.
- **New intake doors.** Each door is now a panel of the duct roof, as on the real jet: it follows the duct's shape and lean, closes
  wall to wall on the ground with the engines running, and lies flush with the duct roof in flight instead of vanishing. The
  stowed main wheels no longer show inside the ducts.
- **Breaking apart looks more like the stock jets.** Losing the nose now drops the whole radome, leaving a bulkhead and radar dish
  behind it, instead of only the pitot. An exposed
  intake duct reads as a metal trunk instead of a black hole. The engines leave with their own stretch of duct, and a broken-off
  nozzle no longer leaves an empty can.
- **Damage shows before the holes from hits.** As a part takes damage from blasts, fire or many hits, small torn patches open
  evenly over it onto the structure underneath, as on the stock jets. Bullet holes still appear exactly where each round lands.
- **The MiG breaks up like a MiG.** Its damage parts are its own now, instead of the stock KR-67's: 32 parts split on the
  MiG-29's own joints (the radome seam, the frame behind the canopy, the wing frame, the nacelle frame, the wing root rib, the
  rib between flap and aileron, the tip rib, the fin roots). A broken cockpit section takes the canopy and nose gear, the
  leading-edge extensions and intakes break off whole, the fins can be shot off on their own, and pylons leave with their wing
  panel. Masses, joint strengths and fuel tanks follow the real jet; the flight model is unchanged.
- **Hits land on the MiG's own shape.** Every part's hitbox is fitted to its own skin, and rounds no longer pass between parts
  along the seams.
- **Ribs, spars and frames inside.** Broken wings show their ribs and spars, with a rib on each side of every joint, and the
  fuselage, engine bays and leading-edge extensions show their frames, through holes and at breaks.
- **Fire, smoke and fuel leaks come from the jet.** A burning tank, a leak, a failed engine's smoke and the debris of a part
  breaking off now start on that part's skin, instead of up to 2 m away (an outer wing tank used to burn in the air ahead of the
  wing). Needs the plugin.
- **Broken edges have frames.** Where a part breaks away, its edge shows a few centimetres of structure instead of a
  paper-thin skin.
- **Breaks tear instead of cutting clean.** The skin along a break is ragged, with teeth and waves, instead of a straight
  line. When a part breaks off, up to 24 torn skin patches rip away from both sides of the break and tumble off (with the
  plugin). Up close only: at a distance the jet keeps its lighter straight-edged skin.
- **More inside.** Fuselage frames have inner flanges and stringers run between them, wing ribs have lightening holes and
  caps, and spars have caps.
- **Broken members stick out.** Where a part breaks off, the ribs, spars and stringers that crossed the joint snap a little
  way past it: the part that stays keeps a ragged stub of each, 7 to 21 cm long.
- **The cockpit section takes its corners.** The leading-edge extensions' forward corners beside the cockpit (the gun bay on
  the left) now break with the cockpit section instead of coming off as a block of their own; each extension runs from the
  frame behind the canopy to the wing.
- **The damage display works again.** It shows every one of the MiG's own parts; most of it had gone blank.
- **No bulkhead edge under the nose.** The bulkhead behind the radome follows the nose's own shape instead of an oval whose
  rim showed through the skin above and below the nose.
- **A broken part falls clear.** A part that breaks off stops colliding with the jet it left, so it never jams in place.
  Needs the plugin.

## 0.9.4
- **The jet as a 3D model for livery painters** (`liveries/model`): `MiG-29.fbx`, the whole jet as the game builds it with its
  textures, and `MiG-29_livery_paint.blend`, a Blender file ready to paint in (the airframe as one object, the livery texture set
  as the brush's target). `tools/model_export` rebuilds both from a build.
- **The nine shared liveries moved to the Steam Workshop** (links in the README): Fulcrum Grey, Desert Tan, Digital Grey,
  Display Blue, 29+20 Special, Tricolour Digital 741, OVT Splinter 917, White 44 and LII Gromov 84. Subscribe to the ones you
  want. The mod itself now carries only the two team liveries for each side, which also makes it smaller. On 29+20, 741 and 917
  the numbers moved to the intake sides, off the body line under the cockpit.
- **Team liveries.** Two for each side, offered only at that side's airbases, so BDF pilots never get PALA's and the reverse:
  **BDF Coastal 07** (two blue-greys, BDF blue/white/green fin sweep and shield) and **BDF Woodland 22** (green and earth
  camouflage), both with the BDF shield on the fins; **PALA Desert 315** (sand, ochre and rust splinter, red fin tips) and
  **PALA Night 513** (charcoal with a red spine and fin sweep), both with the PALA roundel on the fins. The numbers are on the intake sides, where MiG-29s carry them.
  The nine other liveries stay open to both sides.
- **A mission comes with the MiG-29: Operation Fulcrum (SEAD)**, by **@calensk.11**. Take off, destroy Boscali's four radar
  stations, deal with the fighters they send after you, then land and taxi back to the hangars. It is in the game's
  Missions tab while the mod is installed (`mod/missions`).
- **Liveries with the official kit.** Players can now paint MiG liveries with Shockfront's own livery kit and upload them to
  the Steam Workshop from the game, like liveries for the stock jets: `liveries/` has the guide, a MiG builder for the kit and
  the texture templates. The plugin gives the jet the Workshop tag the game's upload asks for (it refused the MiG before).
- **MiG-29 nose gear and wheels.** The last KR-67 parts you could see are gone: the nose leg is an oleo strut sized like
  the real one, with a trailing fork, heavy torque links and a steering unit, the twin nose wheels, and a round landing light
  in its housing on the front of the leg. The torque links stay joined as the strut moves and while the nose wheel steers. Up
  close the leg shows its hydraulic and brake lines, clamped down the back of the strut, a wiper seal, the charging valve and
  the uplock roller. Every wheel looks like the real ones: round-shouldered tyres with tread grooves and the green dished hubs
  of Russian service wheels, with ribs, a bolt ring and a chrome cap. No mudguard on the nose wheels, as on the SMT in service.
  The wheel sizes, ride height, suspension and retraction are unchanged.
- **Square nose wheel well.** Its ceiling followed the structure above it into facets and a lump at the back. It is now a
  square box: a flat ceiling, and a flat step down over its last few centimetres to a plain back wall.
- **No structure under the pylons.** With an empty pylon hidden, a piece of the wing's inner structure showed below the skin
  at the outer pylon station. Inner structure that ends up outside the skin is now left out everywhere.
- Under the hood: the KR-67's leftover objects that did nothing (empty shells and unused pivots) are removed.
- **The MiG-29's own radar, the N019.** It used the KR-67's radar unchanged; it now sees 45 km on the game's scale (the SMT's
  Zhuk-ME 70), scans +-50 degrees instead of +-30, loses low targets against the ground sooner and is easier to jam, as
  the real 9.12's set was.
- **Empty wing pylons are hidden**, as on the game's own jets: a pylon only shows while it carries something (issue #13, thanks
  FIM43-Redeye).
- **Chaff that behaves like chaff.** One press now runs a chaff programme (Configuration Manager > Countermeasures > Chaff
  programme: Single, Short, Standard (default, 8 pairs over about 2 s) or Long). Chaff works when you fly side-on to the
  missile (beaming), the cloud keeps working for a couple of seconds while it stays near you in the missile's view, active
  radar missiles are harder to fool than semi-active ones, and it works better low down when the missile is above you
  (ground clutter). A "Chaff programme" message shows when one starts. The flare and chaff load is unchanged.

## 0.9.3.2 (Update 9.3.2)
**Blueprinter 2.1.1.** Requires Blueprinter 2.1.1 or newer.
- **No dark tint on the canopy from inside after visiting the outside view.** The game draws the cockpit view with a different
  near clip once you have been in the outside view, which uncovered the canopy glass's tinted inside layer: the canopy's sides went
  dark from the cockpit. That layer is now shown only from outside (open canopy, selection screen), as the game's own jets do.
- **Loading-screen tips**: ten short hints on the features players miss (the Cobra key, dropping tanks, holding the R-27R's
  lock, folding the mirrors, separate flare and chaff keys, NO Mirrors, cockpit setups, the SPO-15 panel, night lighting).
- **Works with Aryx's Weaponry Pack** (optional): if [his pack](https://github.com/Aryx3D/AryxWeaponryPack) is installed, a fighter's
  set of his weapons is offered on the MiG-29's pylons (his IR and anti-radiation missiles, fast AGMs, glide and cluster bombs, small
  cruise missile and rockets on the wing pylons; his pods and gun pod on the centreline; not his drop tanks, as the MiGs have their own). Without it nothing changes.
- **Shows up in DOORMAN**: with DOORMAN 1.4 or newer, its Mods page shows the MiG-29's name, description, links and a picture
  (the dusk take-off photo by @calensk.11). Without DOORMAN nothing changes.
- **Clearer install problems**: once Blueprinter has loaded, the log confirms the jet is in the game, or says plainly that its
  .nobp is missing or did not load.
- Built with the new Blueprinter editor, which also fixes material textures not loading properly.

## 0.9.3.1 (Update 9.3.1)
**Bug-fix update: shading and the intakes.** No new features, nothing else changes; update over 0.9.3 as usual.
- **No more dark smears and shadow streaks on the skin, worst round the flaps and ailerons.** The model's normals (the
  directions light and shadows use) were averaged across sharp edges, so whole panels were lit as if they faced 50 degrees away:
  90% of the flaps' and ailerons' area, a quarter of the rest of the skin. They are now rebuilt the way Blender's "smooth by
  angle" makes them (`tools/normals_by_angle.py`): smooth across curves, sharp across creases. This is the fix players were
  making by hand with Reset Vectors in Blender.
- **No structure poking out inside the intakes.** The inner hull (the structure behind the skin that bullet holes show) cut
  through the intake ducts' thin side walls: a few long triangles there reach from the thin wall to the thick fuselage, and the
  hull was set 10 cm deep at the thick end. A hull triangle touching a thin wall now goes no deeper than its shallowest corner.

## 0.9.3 (Update 9.3)
**Fixes and smoother frame rates.**
- **Both antennas back.** The left fin now has the small rear-pointing spike at its tip that the right fin has (the source model
  only had the right one: `tools/fin_antenna.py` mirrors it), and the blade antenna on the spine behind the canopy is back (0.9.2
  took it out because it looked like a loose panel; that was the shading along its thin edges, fixed in this release).
- **Cockpit setups** (new). Make your own cockpit in the [Cockpit Editor](https://github.com/IornMan1213/CockpitEditor/releases/tag/v1.1) (1.1 or newer): move, turn, resize
  or hide any gauge, display or switch panel, add decals. Put the `.cpit` file in the `Cockpits` folder next to
  `MiG29Instruments.dll` and pick it in Configuration Manager (MiG-29 Instruments > Cockpit > Cockpit layout), or cycle setups
  in flight with the "Next cockpit layout key". Default is the stock cockpit, and a file that cannot be used falls back to it.
- **90 flares and 90 chaff** (was 30 of each).
- **Wingtip countermeasure pods** (new "Wingtips" station): a slim pod on each wing tip with 60 more cartridges each: flares,
  chaff, or 30 of each. They add to the jet's own flare and chaff counts while they are on.
- **Separate flare and chaff keys** (optional). Configuration Manager > Countermeasures > Flares key / Chaff key pop flares or
  chaff directly while held, whichever countermeasure is selected; each can be a keyboard key or a HOTAS button
  (`JoystickButton5`, `Joystick1Button5`). Unbound by default: the game's own Countermeasures and Next Countermeasure buttons
  work as before, with or without them.
- **Canopy glass from every side.** The glass was one-sided: it vanished from inside the cockpit and wherever the open canopy
  showed its underside (the aircraft selection screen). It now has an inner layer, as the stock jets' canopies do.
- **A plain grey base: no more star ghosts.** The default livery is now one flat grey (the old camouflage's lighter tone) with the
  panel lines, rivets, weathering, stencils and warning marks. Its camouflage, red stars and "51" are gone, so they can no longer
  show through the other liveries (star outlines on the wings and fins, a ghost "51"). Liveries draw their own markings: the
  display and digital ones now have none, and the desert one keeps its two-tone camouflage (`tools/base_flat.py`). The default
  is now called Fulcrum Grey.
- **Skin shading fixed** (the "normals issue"). Three things made the skin look badly shaded:
  - on every livery but the default, the default's grey camouflage showed through as triangles of lighter and darker skin
    (the liveries now keep only the panel lines, rivets and weathering: `tools/livery_shade.py`);
  - the normal map was in the wrong format for the game, its green channel upside down, so panel lines and rivets were lit
    from the wrong side (`tools/normal_map_y.py`);
  - along sharp edges (the chines, trailing edges, the nose) some faces were shaded as if lit from behind and showed dark
    streaks (`tools/fix_winding.py`).
- **Brake chute brakes the same at any frame rate.** Its drag was added once per frame instead of once per physics step, so on a
  fast PC (144 fps) the chute stopped the jet about three times as hard as at 50 fps, and on a slow one it braked too little.
- **Smarter Cobra button.** The limiters now come back as soon as the move is over (the nose has been past 35 degrees and is back
  under 15, or the jet has slowed below 140 km/h) instead of always after 4 seconds; "Cobra time" is now the longest it stays off.
  A short tone sounds when the limiters go off and when they come back (Configuration Manager, MiG-29 Instruments > Flight >
  Cobra sound).
- **Keys behave.** The Cobra, jettison, mirror and cockpit-setup keys no longer fire while you type in chat or a text box (Ctrl+C
  is copy) or while the game is paused, and Ctrl+M no longer folds the MiG's mirrors while you fly another aircraft. Each key's
  description now says how to bind a joystick button, including one on a particular controller (`Joystick1Button5`).
- **Cockpit lights follow the sun.** The night panel lighting fades in by the height of the game's sun instead of at fixed times
  (06:30 and 18:30), so it comes on at dusk on every map.
- **Less work for jets far away.** The nozzle petals of distant MiGs are no longer moved every frame where they are not even drawn,
  and the plugin no longer searches the whole scene to find each new MiG's parts.
- **Bullet holes cost less.** No extra checks on bullet impacts when there is no MiG in the mission, at most 12 new holes per frame,
  and the materials made for a jet's holes are freed when it goes (they stayed in memory until the next mission).
- Small per-frame memory allocations in the cockpit instruments removed (less garbage-collection stutter).
- **R-27R "hold the lock" cue.** While an R-27R you fired is guiding, a line under the crosshair says to hold the lock, with the
  time to impact; if its target drops out of your target list it says the lock is lost (the missile can no longer guide).
  Configuration Manager, MiG-29 Instruments > Weapons > R-27R lock cue.
- **Install check.** If two copies of the mod are installed (an old version left behind, or the same one under GitHub's dotted
  file name), or the plugin and the .nobp come from different releases, the game says so the first time you fly the MiG, and the
  log lists the files.
- **One download.** Releases now come as a single zip (`MiG-29-Fulcrum_x.y.z.zip`, what NOMM installs) holding the `.nobp`, the
  plugin and the credits. The separate `.nobp` download is gone: GitHub renamed it to `MiG-29.Fulcrum_…`, so hand installs could
  end up with two copies of the mod.

## 0.9.2 (Update 9.2)
**A proper damage model, less lag, a cleaner dash and a cleaner skin.**
- **Damage like the stock jets.** Hit parts now gather soot, dented panels and black scorched patches that spread as they take
  more damage, burnt-through holes like the stock jets', and a part that is shot out breaks off. Before, a damaged part simply
  went flat black all over. Behind every hole is solid structure a few centimetres under the skin, so you never see through the jet.
- **Clean break-up.** Parts that come off now break along straight edges that follow the jet's hit zones (diagonal across the
  wings, like a stock jet's panels) instead of tearing away as fans of spikes. What breaks off is the piece that was hit.
- **An inside, like the stock jets.** Behind the skin every part now has an inner hull in the game's own interior structure
  (frames and stringers; honeycomb in the radome) and the RD-33 engines sit in the nacelles, so where a part has broken off you see the jet's
  insides instead of the sky through a hollow shell.
- **Less lag with several MiGs around.** The MiG's own parts were outside the game's level-of-detail system, so every MiG in view,
  AI jets far away included, drew all ~250 of its parts (cockpit, 96 nozzle petals, wells, doors) at full detail. Now the
  cockpit, wells and inner parts are drawn only up close (~470 m), the outside out to ~2.3 km, and beyond that just the airframe,
  culled at ~46 km like the stock jets. Parts only seen inside wells and intakes no longer cast shadows.
- **Instrument panel side wings enlarged.** The two angled side panels now fill the space out to the cockpit walls and up under the
  glareshield, and every instrument on them (radar screen, SPO-15, gear lights, engine gauges, caution panel) sits inside the
  panel with a border round it; several used to hang over the panel edges with gaps around them. The small holes to the sky at the
  panel's top corners are closed.
- **Caution panel no longer hidden.** The front ends of the side consoles rose into a nose that hid the bottom of the caution panel
  from the pilot's seat; they are level now.
- **No more ghost markings.** The source model's stars, board numbers "71", fin badges and stencils were still baked into the
  skin's shine (metallic / smoothness) texture, so they showed through every livery as faint shiny or dull shapes. They are gone;
  each livery still paints its own markings.
- **Bullet holes where you were hit.** Holes are punched where rounds and fragments actually strike, sized like the stock
  jets', instead of appearing in fixed spots on a damaged part.
- **No more stray pieces.** The structure behind the skin no longer pokes out over the nacelles and nozzle covers, and the odd
  vertical stalk behind the cockpit (the source model's dorsal antenna) is gone.
- **Slimmer windscreen bow.** The black frame across the windscreen and its three mirrors are much slimmer and hug the glass,
  for a far clearer view out; a streaky second arch under it and slabs along the sills (the inner structure showing through)
  are gone.
- **Dash corners closed.** The gaps between the instrument panel and the windscreen frame, where the outside showed through,
  are filled in panel colour; the side panels now run out to the cockpit walls, and the radar screen sits inside the panel with
  a border instead of hanging over its edge.
- **No more star shadows on the wings.** The source model's wing stars were still in the skin's shading texture and showed as
  dark star outlines through every livery.
- **Stiffer nose gear.** The nose leg no longer sags, dives under braking and bobs.
- **Rank 2, $50 M.** The MiG-29 is now an earlier, cheaper jet (rank 2, $50 million); the MiG-29SMT mod is the modern upgrade.
- **Dark patches fixed.** About a hundred faces on top of the engine nacelles and at the front of the LERX (and a few in the
  cockpit) had their shading normals pointing inward and were lit as if from inside; they shade correctly now.

## 0.9.1 (Update 9.1)
**Cobra button, a stiffer airframe, wing vapour like the real jet, more thrust and a realistic radar signature.**
- **Cobra button.** Ctrl+C turns Stability Assist (the pitch, g and angle-of-attack limiters) off for 4 seconds so you can pull
  the nose past vertical for a Cobra or another post-stall move, then turns it back on by itself; press again to end it early.
  Works below about 630 km/h. The key (a joystick button works too) and the time are in Configuration Manager under
  MiG-29 Instruments > Flight.
- **The airframe no longer comes apart under high g.** In a hard pull the wings visibly rose off the fuselage. The game holds the
  parts of the jet you fly together with physics joints, and they stretched under load; they are now solved five times as
  precisely and stay put. Damage and parts breaking off are unchanged.
- **Wing vapour like the real MiG-29.** At high angle of attack a sheet of vapour now forms over the whole upper wing, from the
  wing root to near the tip, instead of a small puff by the fuselage side.
- **5% more thrust.** The RD-33s give 51.9 kN dry and 89.7 kN with afterburner (were 49.4 and 85.4), which also stands in for the
  ram-air boost the game does not simulate.
- **Realistic radar signature.** The MiG had kept the KR-67's stealth-fighter radar size (0.0015); it is now 0.2, matching the
  real jet's 5 m² on the game's scale (between the T/A-30 trainer and the A-19). Radars and radar missiles now pick it up about
  3.4 times farther away, as for any conventional fighter. Stores still add to it.

## 0.9.0 (Update 9.0)
**Airbrakes, brake chute and intake doors, like the real jet.**
- **Airbrakes.** The MiG-29's two speed-brake panels on the tail between the engines, one on top opening up and one underneath
  opening down, are cut out of the skin and open with the throttle at idle, as on the game's other fighters (drag and the stock
  airbrake sound included). Shallow wells under them close the holes when they are open.
- **Brake chute.** After touchdown, with the throttle at idle above about 110 km/h, the cross-shaped brake chute streams from
  its housing at the tip of the tail and shortens the landing roll. It is dropped once the jet slows below about 30 km/h, or if
  the pilot opens the throttle to go around, and falls to the runway. Once per landing.
- **Intake FOD doors.** On the ground with an engine running, below 200 km/h, the doors in the roof of each intake duct swing
  down and seal it, as on the real MiG-29 (the cockpit's ПЗУ light already showed this); they open on the take-off roll.
- The mod's own readme (in the download) brought up to date, and a guide for weapon modders (`WEAPON_MODS.md`).

## 0.8.9 (Update 8.9)
**Missiles sit right on the pylons, landing gear fixed.**
- **Missiles no longer float under the pylons.** The R-27's AKU-470 rail was 3.15 m long under a 2.1 m pylon fairing, so its
  ends hung in the air; it is now 2.1 m and sits fully under the fairing. The outer pylon fairing slopes 2.5 degrees nose-down and
  the level rail touched it only at the front (up to 10 cm gap further back): the outer station now follows the fairing. The inner
  and middle fairings slope the same way and sat about 4 cm above their rails (10 cm at the back): those stations now follow them too.
- **Missile launchers reshaped** after the real APU-73, APU-60 and AKU-470: box-section beams as wide as the pylon fairing, with
  a wedge nose and tail, a guide rail and hanger shoes the missile hangs from, instead of flat boxes. Every MiG missile now points along the fuselage, as on
  the real jet (they were tilted 2.5 to 5 degrees nose-down with the sloped pylons); each launcher fills the wedge between its
  sloped fairing and the level missile.
- **Fixed the main gear breaking on landing after the gear had been raised and lowered.** When the legs locked down, the
  retraction-path code kept holding one or both of them about a degree short of fully down; the game reads that as a bent leg and
  broke it on touchdown. Spawned jets were never affected, which is why it only showed after a takeoff.

## 0.8.8 (Update 8.8)
**Working mirrors, carrier take-off.**
- **Working rear-view mirrors** with the [NO Mirrors](https://github.com/IornMan1213/NuclearOption-Mirrors) plugin (0.0.2 or
  later, also on NOMNOM): the three canopy mirrors reflect for real, the centre one straight back over the spine, the side ones back past each side
  of the canopy. They are slightly convex for a useful field of view. Without the plugin they are plain grey glass.
- Mirrors now start unfolded (Ctrl+M still folds them; the option is in Configuration Manager under MiG-29 Instruments > Cockpit).
- **Carrier spawning.** The MiG can be picked from the Hyperion class carrier's hangars, as the KR-67 can.
- The tailplane's static-discharge wicks were left floating behind the stabilators; they now sit on them and move with them.
## 0.8.7 (Update 8.7)
**More weapons, five new liveries, an option to hide the HUD, folding mirrors.**
- **More base-game weapons.**
  - Inner pylons, on top of what they had: IRM-S2 (single and pair), IRM-S1 pair, AGM-48 (pair and triple), AGM-68, ARAD-45,
    AGM-99, PAB-125 (pair and quad), PAB-250, PAB-250LR, PAB-80LR pair, AGR-18 rocket pods (single and triple), the 20 mm gun pod,
    ECM and radar jamming pods, and the GPO-N 1.5 kt nuclear bomb.
  - Middle pylons: the same lighter set, single stores only. Side-by-side racks on both the inner and middle pylons touched.
  - Outer pylons: IRM-S2, MMR-S3, IRM-S1, AGM-48, an AGR-18 pod, ECM pod, smoke and flare pods.
  - The centreline station now takes weapons, not just the drop tank: GPO-500, GBM-500LR, PAB-250 (single and triple),
    PAB-125 quad, CBO-400, GPO-2P Auger, AGM-68, both GPO-N nuclear bombs, the 20 mm gun pod, and jamming, ECM and smoke pods.
- **Five new liveries**, after MiG-29 profile drawings: 29+20 Special (yellow, red and black), Tricolour Digital 741, OVT Splinter
  917, White 44 and LII Gromov 84. Each has its own numbers and fin markings.
- **Hide flight HUD option** (Configuration Manager, MiG-29 Instruments > HUD). While flying the MiG it hides the on-screen
  flight readouts, pitch ladder, compass and velocity vector, so you fly by the cockpit gauges. The map, target markers, mouse-aim
  cursor and other mods' overlays stay. A second option keeps the weapon, countermeasure and damage readouts.
- **Folding mirrors.** The three rear-view mirrors fold up against the canopy, out of the forward view (on by default). Ctrl+M
  folds and unfolds them in flight; both are in Configuration Manager under MiG-29 Instruments > Cockpit.
- **Livery editor for modders**: blender/livery_edit.py opens the MiG in Blender, ready to paint a livery on the model; the build
  ships the result as "Fulcrum Custom".

## 0.8.6 (Update 8.6)
**Round afterburner, gun fixed.**
- **Afterburner.** The afterburner glow came from the donor jet's flat 2D nozzles and showed as a glowing rectangle inside the
  round RD-33 nozzles. It is now round and sits inside the nozzle. The afterburner flame was missing entirely (and was set
  0.73 m above the nozzle); there is now a round flame trailing from each nozzle exit, growing with afterburner.
- **GSh-30-1 cannon.** Rounds left the jet from inside the wing root, about 4.5 m behind the gun. They now leave from the gun
  port on the left side of the forward fuselage, beside the cockpit.

## 0.8.5 (Update 8.5)
**Landing gear rebuilt, new engine nozzles, R-27R fixed.** Everything fixed since 0.8.1:
- **Main landing gear, rebuilt to work like the real MiG-29.**
  - New main legs modelled from scratch: slim MiG-style legs with the wheel on the outboard side. Wheels, suspension and ground
    handling are unchanged.
  - The legs retract as on the real jet. Each leg swings forward and up beside the intake with the wheel edge-on, then the wheel
    turns flat and tucks into the wing root above the intake. With the MiG-29 Instruments plugin installed the gear follows this
    path, on AI MiGs too; without it the legs take a simpler arc that still ends fully hidden.
  - New forward gear doors on the top of each intake side, as on the real jet, so the wheel no longer goes through solid skin.
    They hang open below the intake while the gear moves.
  - Stowed gear stays hidden whether it was raised in flight (wheels hanging at full suspension travel) or the aircraft spawned
    with its gear up. Before, a main wheel raised in flight poked into the intake.
  - No more strut bracket showing through the top of the wing.
- **Wheel wells.** The gear bays were open holes you could see straight through. They are now closed wells shaped around the
  gear, with a detailed texture (frames, rivets, hydraulic lines, wiring, stencils) and surface relief. The gear doors have a
  painted inner side.
- **Gear doors open the right way.** The left nose and main doors swung up through the fuselage; all doors now swing down.
- **Nose gear stows cleanly.** The stowed nose strut hung 15 cm below the closed doors. Every part now ends up at least 10 cm
  inside the bay.
- **Landing light.** It was a bright light shining in every direction, later a glowing panel floating beside the strut. The lamp
  now sits on the front of the nose strut, aimed ahead and slightly down to light the runway, and stows with the gear.
- **Navigation lights** sit on the wingtip edges with lamp-sized glows instead of hanging in the air off the tips.
- **New engine nozzles, modelled from scratch.** RD-33 nozzles replace the model's low-poly cans: feathered shrouds, inner
  petals, heat-tinted metal, and afterburner flame holders inside. The petals move with the engine: open with the engine off,
  partly closed at idle, closed at full power, wide open in afterburner (also on AI MiGs).
- **R-27R fixed.** It exploded at the pylon when fired without a target, and the blast damaged the launching jet. It now leaves
  the rail unarmed and arms itself after one second. Fired without a target it flies straight ahead and self-destructs after
  its motor burns out; with a radar target it guides as before.
## 0.8.1
**Interior polish.**
- **Equipment bay behind the seat.** The space under the rear canopy, between the seat and the canopy's rear edge, was empty:
  looking over your shoulder you saw straight out of the aircraft. It is now a closed bay modelled for the mod:
  - A deck, side walls and canopy sills.
  - A riveted rear bulkhead shaped to the canopy, with a ФОНАРЬ stencil and an access hatch.
  - Two avionics blocks with data plates, connectors and carry handles.
  - A radio box, two blue oxygen bottles in straps with valves and lines, and cable looms.
  - The bay also shows through the rear canopy from outside.
- The K-36 seat has its canopy breakers on the headbox, and the seat's guide rails are on the bulkhead behind it.
- **Windscreen bow and mirrors, from scratch.**
  - Inside the cockpit, the model's low-poly bow, black blades, mirror plank and stray mirror lump are gone.
  - In their place is a clean dark-grey bow fitted to the gap in the glass, covering the windscreen and canopy seam.
  - It carries three rear-view mirrors: one at the top and one in each upper corner.
  - The model's bow still shows from outside, with the livery.
- **Real switches.** Every toggle on the consoles, pedestal and wall boxes is now a 3D bat-handle lever, thrown to its drawn
  state, and every rotary selector is a 3D knob with a white pointer. They used to be printed flat on the plates.
- **Sharper cockpit textures.** The cockpit atlas is now 4096 px instead of 2048, so switch legends, placards, rivets and
  gauge faces stay crisp up close.
- **Rebuilt K-36DM seat.** It was made of flat slabs; now it has:
  - three separate padded back cushions;
  - split thigh pads with a front roll on the survival-kit box;
  - a rounded headbox with a raised head pad and side wings;
  - small canopy breakers at the back of the headbox top (they had looked like horns);
  - trim on the bucket edges;
  - flat webbing shoulder and lap straps meeting at a metal quick-release buckle, plus a negative-g strap.
- **Circuit-breaker panels (АЗС)** on both cockpit walls above the consoles: three rows of 3D breaker buttons with legends.
- Seat fabric is plain now; the printed quilting showed as stray diagonal slashes.
- Fixed: the bulkhead behind the seat and the footwell's front wall faced away from the pilot, so the game didn't draw them
  (you could see out of the aircraft past the seat). Both face into the cockpit now.

## 0.8.0
**Drop tanks and chaff.**
- **PTB-1500 centreline tank** (1,500 L, about 1,180 kg of fuel) on a new belly station between the engine nacelles, and
  **PTB-1150 wing tanks** (1,150 L each) on the inner pylons. Both are modelled for the mod.
- **External fuel is used first**, as on the real MiG-29: while the tanks hang, they keep the internal tanks full. The aircraft's
  weight follows the fuel: a full tank weighs what it should, and dropping one sheds only the empty tank and the fuel left in it.
- **Drop on command:** select the tanks and fire like any store (one per press), or press **Ctrl+J** to jettison them all.
  Both are blocked with the gear down. When tanks you carry run dry, the new **ПТБ** caution light comes on (it replaces the
  rarely seen АККУМ light). AI MiGs drop their tanks once they are empty. Optional: `Drop empty tanks automatically`.
- **Chaff**: the MiG now carries a chaff dispenser, using the game's own radar chaff (no stock aircraft carries it).
  It decoys active and semi-active radar missiles, works best when the missile sees you side-on and is close, and fills
  a glittering cloud behind you. Cycle countermeasures to pick it: IR Flares, Radar Chaff, Radar ECM.
- **MiG-29 dispensers**: flares and chaff now fire upward from the BVP-30-26M dispensers on the tail booms, as on the real
  aircraft, instead of from the KR-67's engine tops. 60 cartridges in all, as on the real jet: 30 flares and 30 chaff
  (the KR-67 carried 72 flares). The Radar ECM stays (the 9.13's internal Gardeniya jammer).
- New preset loadouts: Long-Range CAP (PTB-1500 / R-27R / R-73) and Ferry (three tanks / R-73).
- The instruments plugin (now also the stores plugin) is required for the tanks to give fuel.

## 0.7.1
- Packaged for mod managers ([NOMNOM](https://github.com/KopterBuzz/NOMNOM) / NOMM): each release now starts with
  `MiG-29-Fulcrum_<version>.zip`, holding the .nobp, `MiG29Instruments.dll` and `CREDITS.txt`.
- The instruments plugin's version now follows the mod version (0.7.1), as mod managers expect.
- No gameplay changes from 0.7.0.

## 0.7.0
**Every cockpit instrument works.** Install `MiG29Instruments.dll` (a small BepInEx plugin) next to the .nobp.
- 20 needles: airspeed and Mach, altimeter (two hands), vertical speed, angle of attack, g meter, radar altimeter, both engine
  tachometers and exhaust temperatures, fuel, hydraulics, oxygen, cabin altitude, and the clock (mission time of day).
- A real attitude ball (pitch and bank) and a turning HSI compass card.
- 24-light caution panel: every caption reacts to something (engine fire and damage, generators, hydraulics, fuel low and
  reserve, low altitude, angle of attack, over-g, overspeed, missile inbound, radar lock, canopy, gear, flaps, brakes, intake
  guards, afterburner, master caution).
- SPO-15 radar warning receiver: sector lamps toward each radar painting you, signal-strength bar, threat type; flashing for
  missiles. Gear lights: green down and locked, red in transit.
- Rudder pedals slide with your rudder input; the landing-gear lever (left of the radar altimeter) swings down and up with the
  gear.
- Night lighting for the panel and consoles (BepInEx config `Cockpit / Night panel lighting`, 0-4, default 1).
- Fixes found testing in game: the cockpit is on the game's Cockpit layer (parts of it were clipped away in the cockpit view),
  with an exterior copy for the outside view; it no longer takes the airframe's damage shading (holes and livery tint); the
  side-panel instruments sat tilted into the panel; the radar screen sat behind the side panel; a gap above the side panels
  showed outside.

## 0.6.0
**New cockpit, modelled from scratch for the MiG-29** (no parts from other aircraft):
- Turquoise MiG-29 (9.12-style) instrument panel with a T layout: attitude indicator, HSI, airspeed/Mach, altimeter, AoA/G and
  vertical speed, plus RWR, engine RPM and temperature, fuel, hydraulics, oxygen, cabin altitude, radar altimeter and clock. All
  dial faces are drawn for the mod, with Russian markings.
- Black glareshield, ILS-31-style HUD on the coaming, master warning lamps either side of it, caution-light panel.
- Side consoles with switch panels, knobs and toggles; a throttle quadrant with twin throttle levers on the left; equipment boxes,
  cable looms and the canopy handle on the walls.
- Centre stick between the pilot's legs, rudder pedals, tread-plate floor, rear bulkhead and avionics deck behind the seat.
- K-36-style ejection seat with headbox, harness and yellow/black ejection handle.
- The game's tactical display now sits in the panel as the radar/IRST screen; the stick, throttle and warning lamps still move
  and light as before (they keep the game's own animated parts, with new models).
- The pilot sits 17 cm further back, against the new headrest (the view had been crammed up against the windscreen bow).
- The cockpit fits the airframe exactly: walls, rails and glareshield are fitted to the fuselage and kept clear of the canopy
  glass, and the interior is visible through the canopy from outside.
- The 0.5.3 missile/rail clearance fix is confirmed: missiles no longer blow up the aircraft at launch.

## 0.5.3 (testing)
- Missiles hang 1.5 cm below their rails and the rail colliders stop 3 cm short of them, so a launched missile no longer spawns
  touching the rail on the wing. Attempted fix for "the aircraft explodes when firing missiles"; needs confirming in game.

## 0.5.2
- Fixed the jet flipping over backwards above ~70 % throttle and pitching up uncontrollably at low speed: the engine thrust acted
  0.73 m below the centre of mass (at the MiG's real nozzle height), so full afterburner out-muscled the weight on the main
  wheels and the tail. Thrust now acts at centre-of-mass height; the nozzles and exhaust effects are unchanged.
- Cockpit: a dark floor and bulkhead close the gaps under the panel (the MiG model has no real cockpit floor).

## 0.5.1
- Fixed R-27R and R-27T: their copied seekers lost the reference to their own missile, so every launch threw a
  NullReferenceException at launch and on every physics tick (tens of thousands of errors, frame-rate drops) and the missiles
  did not guide. Seeker mode also taken from the seeker donor.
- Cockpit reworked: the KR-67 glass-cockpit panel (tactical screen, MFDs, side-stick and throttle in their own mounts) framed by
  the MiG's windscreen arch, mirrors, sills and seat. The full MiG cockpit still shows from outside.

## 0.5.0
**Weapons**
- GSh-30-1 cannon replaces the KR-67's 27 mm: 150 rounds, ~1,650 rpm, 870 m/s, muzzle in the left wing root.
- R-27T (infrared R-27, fire-and-forget) on the AKU-470 rail, and R-60M (light infrared dogfight missile) on an APU-60 rail.
- Pylon options: inner R-27R / R-27T / R-73 / R-60M, middle R-73 / R-60M, outer R-73 / R-60M.
- Default loadout: gun + 2x R-27R + 4x R-73. Three preset loadouts (air superiority, dogfight, strike), which AI-flown MiGs also
  use (they previously took off with only the gun).

**Cockpit**
- The model's own MiG-29 cockpit is shown from the pilot's seat; the game's tactical display and warning lights sit on a
  retrofit console in the lower panel.

**Looks**
- New liveries: Fulcrum Digital Grey (pixel camouflage) and Fulcrum Display Blue (display-team scheme).
- Two new loading screens (Digital Grey, and a Display Blue pair).
- Exterior clean-up: no KR-67 canopy frames or seat headbox poking through the canopy, nose wheel stowed inside the fuselage,
  main-gear struts folded further in, dark intake ducts hide the stowed main wheels, landing light moved onto the nose-gear
  strut.

## 0.4.2
- Cockpit damage display: smooth part borders (per-pixel height raster and a box-vote smoothing pass) instead of jagged wing-root
  edges; per-part images match the outline exactly.

## 0.4.1
- Fixed the aircraft exploding on spawn: hitboxes are the KR-67 part colliders scaled to the MiG again, with lift points re-placed
  so handling is unchanged.
- Fixed missiles hanging below the pylons (stock mount scales reset; missiles are true size on their rails) and inside-out faces
  on the R-73 nose and rail fronts.
- Fixed a cockpit pylon-indicator error at spawn.

## 0.4.0
- Opening canopy (rear hinge) and ejection, gear doors, the MiG's own damage display and map icon, Desert Tan livery, loading
  screens.

## 0.3.0
- Flight model tuned to MiG-29 data with an offline re-implementation of the game's aerodynamics; RD-33 engines; all-moving
  stabilators.
- R-27R and R-73 modelled from scratch, three pylons per wing.

## 0.1.0 - 0.2.x
- First flyable build: the Sketchfab MiG-29 on the KR-67 Ifrit's systems, split into the game's damage parts, with moving
  control surfaces and MiG-placed landing gear.
