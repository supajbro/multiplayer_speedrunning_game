# Map design guide

Use this guide for race tracks and movement challenges in `Assets/_Project/Scenes/`. Keep [PlayerMovementTest](Assets/_Project/Scenes/PlayerMovementTest.unity) available for isolated movement tests. Build a new track in its own scene unless revising an existing one.

## Design a sector

1. Sketch the four start positions, the next checkpoint and the recovery path first. Draw each route from the previous landing through the next turn. A jump that works from a standing start can fail at racing speed.
2. Give each split a visible choice before the takeoff. Show the destination, the relevant obstacle and where a miss leads. Use signs, shapes and edge markings alongside colour. Keep arrows and paint free of collision.
3. Give each balloon profile a reason to exist across the course. Routes may overlap. Leave room for skilled players to cross between them or find faster combinations.
4. Rejoin routes at visible timing lines. Keep players in sight across elevations where practical. Allow four runners to enter the opening straight and pass through merges without a single compulsory precision lane.
5. Place the next decision far enough beyond the landing for the runner to steer and the camera to settle. Check the fastest approach, including momentum from the previous sector.

| Route cue | Favoured profile | Design opportunity | Failure or alternate line |
| --- | --- | --- | --- |
| Red / street | 1 balloon | Long straights, slide ducts, fast outside turns | Wide bend around a narrow inside cut |
| Amber / technical | 2 balloons | Offset balconies, wall kicks, chained landings | Lower platform feeding back into the race |
| Blue / roofs | 3 balloons | High ledges, long gaps, elevated corner cuts | Drop to a playable lower route |

These are route preferences. A raised ledge can reward extra balloons while still allowing an expert wall kick. Test alternative solutions before blocking them. Preserve shortcuts that reward execution and still cross the required gates in order.

## Size jumps from the active controller

Check the settings referenced by the scene's runner. The current [default asset](Assets/_Project/Settings/Player/DefaultPlayerControllerSettings.asset) and [motor](Assets/_Project/Scripts/Player/PlayerMotor.cs) give the following baseline in metres and seconds. Serialized scene or prefab overrides take precedence over C# defaults.

| Balloons | Run m/s | Jump height m | Rise / fall gravity m/s² | Airtime s | Level travel m | Dive speed m/s | Wall push m/s |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 0 | 8 | — | 42 / 60 | — | — | — | — |
| 1 | 14 | 2.1 | 28 / 40 | 0.71 | 10.0 | 19 | 13 |
| 2 | 12 | 2.8 | 21 / 30 | 0.95 | 11.4 | 18 | 12 |
| 3 | 10 | 3.5 | 15 / 22 | 1.25 | 12.5 | 17 | 11 |

Travel estimates assume a full held jump, straight approach at normal running speed, fixed balloon count, level landing and no boosts. With jump height `h`, ascent gravity `gr` and descent gravity `gf`, estimate airtime as `sqrt(2h/gr) + sqrt(2h/gf)`. Multiply by run speed for horizontal travel. Recalculate if the motor changes. This estimates centre travel, not a safe edge-to-edge gap.

### Starting dimensions for a greybox

| Feature | First pass | How to check |
| --- | --- | --- |
| Grid and main route | 12–16 m grid, 8–12 m main path | Run four abreast into the first choice |
| Branch and precision routes | 4–6 m branches, 1.5–3 m optional beams | Allow steering error and a visible fallback |
| Level gaps | 6–8 m common, 10–12 m optional | Test actual run-up, approach angle and landing depth |
| Ledge rises | 1.5 m common, 2.4 m technical, 3.1 m aerial | Measure top to top and check clearance on ascent |
| Slide duct | About 1.2 m clear height, 4 m length | Enter above slide speed, stay low throughout and stand safely on exit |

Treat these dimensions as starting points. Measure clear space between colliders. Check the following details in the current controller.

- The capsule radius is 0.36 m and standing / low heights are 1.85 / 0.90 m. Step height is 0.36 m, slope limit 48° and ground snap 0.27 m. Watch for snagging seams, accidental steps and steep ramp transitions.
- On a missed landing, the capsule slides down and away from a lip steeper than the slope limit. Keep a clear fall path below exposed edges. Headless checks reproduced the snag with two balloons while holding forward into a box edge or diagonally into a corner. After the fix, upright and diving runners cleared both contacts. Jump parameters and the travel estimates above are unchanged.
- Slide entry requires 6 m/s and the exit threshold is 2 m/s. Slide jumping can add 1.5 m/s. A dive can preserve higher horizontal speed. Leave enough landing depth for both early and late takeoffs.
- A wall kick needs an airborne runner close to a suitable collider. Wall reach is 0.16 m beyond the capsule radius. Give the approach a clear face and test the outgoing angle and carried speed. Decorative seams can change the wall normal.
- Check short jumps, full jumps, late takeoffs, dive timing and overspeed. A landing above the takeoff reduces range. Avoid combining maximum height and maximum distance in one required jump.

## Balloons, combat and recovery

- Verify the available actions in [LocalPlayerInput](Assets/_Project/Scripts/Player/LocalPlayerInput.cs). Number keys and Q/E for balloon changes are editor/development controls. A normal run must work without them. Keep balloon pickups on traversable decks away from checkpoint and spawn areas. Leave an open line beside each one so a runner can keep a faster profile.
- A [balloon pickup](Assets/_Project/Scripts/Player/BalloonPickup.cs) adds one balloon to a live runner carrying one or two. Full runners and runners awaiting respawn leave it available. Movement uses the new profile from the next simulation step. The table above still applies to fixed counts. Recheck takeoffs after a pickup, especially when carrying speed from a faster profile.
- [DartPistol](Assets/_Project/Scripts/Player/DartPistol.cs) can pop balloons in flight. Test a hit before takeoff, near the apex and before landing. Give exposed routes cover or a reachable fallback. Check sightlines from the camera and muzzle to the balloons, including from higher routes.
- Losing the last balloon or falling below world Y −12 m starts a 3 s countdown for players and bots. The race clock continues. During the wait runners cannot move, shoot, be targeted, collect balloons or advance gates. They return to their current checkpoint (grid before the first gate). The player refills to three balloons and bots resume their preferred profiles. Keep recovery decks above the kill threshold and include the delay and lost distance when comparing shortcuts.
- Headless movement checks verified both respawns on tick 360 at 120 Hz, including a saved countdown restored halfway through a fall. The timer does not change live jump distances or speed settings.
- Place checkpoint spawns on stable ground with clear headroom, camera space and enough run-up for the next obstacle. Test from rest after a fall. Avoid spawning directly in an unavoidable line of fire.

## Race logic and AI

For each track, document its sector axes, ordered gates, valid routes, spawn positions and bot actions. Check how placement is computed before adding switchbacks or paths that run backwards. A shortcut should save time through skill or risk while preserving checkpoint order.

### Rooftop Rush

- [RooftopRush](Assets/_Project/Scenes/RooftopRush.unity) has four clockwise sectors. Market, Foundry, Cranes and Terminal each use their own local +Z as forward and local X for lane position. The final gate is the finish.
- [RooftopRun](Assets/_Project/Scripts/Player/RooftopRun.cs) uses the player's start and looks up `Grid 1`, `Grid 2` and `Grid 4` under the start's parent. Preserve these names and references or update the lookup. Each gate's parent defines the bot's sector frame.
- Each sector spawns five optional pickups at local deck coordinates (X, Y, Z) from `PickupSites` in RooftopRun. Express (−15, 0, 52) is beyond the slide duct. Technical has Run-up (−2, 0, 35) and Crossing (2, 3, 89). Roofs has Launch (15, 0, 35) and Roof 2 (15, 6.2, 65). Move the sites with their decks if the layout changes.
- The local runner collects in the current sector when their feet are within the 0.85 m ring and between −0.1 and 1.5 m above the deck. Each pickup is available once per race, including across falls. T restarts the race and restores all pickups. Bots ignore them to preserve scripted takeoffs. The markers have no colliders and are excluded from dart targets.
- Headless pickup checks verified solid ground at all 20 sites, clearance from gates, full-count passes, misses, single collection and restart. The probe positioned the runner directly at test points. Human approaches, visibility and collection during combat remain unverified.
- Headless countdown checks verified all four runners returned to their grids after 3 s, a pickup stayed available at zero balloons, both deaths returned the local runner to checkpoint 1, a death at gate 2 did not advance it, and T restart cleared the timer. After restart with darts disabled, Kick finished in 47.46 s, Sprint in 51.50 s and Glide in 60.08 s without resets. Balloon loss was injected directly. Live dart timing and countdown readability remain unverified.
- The runner's feet must cross the next gate within local X ±21, Y from −0.1 inclusive to 25 exclusive and Z from 0 inclusive to 12 exclusive. The gate also becomes the respawn point. Check all lanes, especially airborne skips. Placement uses gate order and local Z progress within the sector.
- [RooftopBot](Assets/_Project/Scripts/Player/RooftopBot.cs) has authored takeoffs, wall kicks, steering, slide windows and a final dive. Sprint takes street, Kick takes technical and Glide takes roofs. Each starts a sector with its preferred balloon count. Moving a pad, changing a sector transform or tuning movement can invalidate the inputs. Update and retest the affected sequences. New layouts need their own route data.

### Sky Drift

- [SkyDrift](Assets/_Project/Scenes/SkyDrift.unity) runs along world +Z. Lift Off, Double Drift and Summit start at Z 0, 124 and 268. Cross each timing line in order at Z 124, 268 and 434. The first two gates respawn at X 0, Y 0.015. The four grid slots are at Z 4, Y 0.015 and X −4.5, −1.5, 1.5 (player) and 4.5. The race uses the same gate bounds, countdown, standings and T restart as Rooftop Rush.
- With `skyCourse` enabled, [SkyRoute](Assets/_Project/Scripts/Player/SkyRoute.cs) supplies bot steering and three optional pickups per sector at local Z 18, Y 0, X −15, −3 and 15. Sprint takes red (X −12), Kick amber (0) and Glide blue (12). Switch lanes on the wide merge decks. The lower red ledge also offers a way around the higher climbs after losing balloons.
- Enter a 4.04 m wide shaft, jump beside a striped wall and press jump again to kick across. Chain off the opposite face for more height. A missed climb has a flat floor to retry on. The first crest is at local Z 44. Jump just before the white lip near Z 61 onto a striped crown at Z 74. Double Drift adds another crown 16, 19 or 22 m ahead depending on lane. Summit adds a second climb to a crest at Z 128. Missing the floating decks costs a fall and the normal respawn delay.
- Only the flat, marked 10 m diameter caps carry [BalloonCrown](Assets/_Project/Scripts/Player/BalloonCrown.cs). Envelopes, baskets, clouds and distant balloons are scenery. A landing automatically preserves horizontal velocity and launches at `sqrt(2 × riseGravity × height)` for 5, 8 or 11 m of rise with one, two or three active balloons. No jump hold is required. Midair balloon loss changes subsequent gravity. Zero balloons starts the standard countdown. Ordinary surfaces and jump profiles are unchanged.
- Bots jump at Z 31, kick near Z 36 and ease off before takeoff at Z 59. Carrying full wall speed to the lip can overshoot the first balloon, especially on blue. The final climb repeats the wall sequence 84 m farther on. A bot making less than half a metre of forward progress in two seconds retries from its spawn.
- In headless motor runs each profile cleared four wall kicks and four bounces without misses or resets, and each cleared both checkpoint starts from rest. Red has the fastest clean time over equal distances, but one dart can cost a respawn. All nine pickups had ground. Measured rises were 5, 8 and 11 m above resting foot height. Popping one of three balloons just before a regular or diving landing produced the two-balloon launch in both cases.

| Bot | Lift Off | Double Drift | Summit | Full run |
| --- | ---: | ---: | ---: | ---: |
| Sprint | 8.50 s | 10.03 s | 10.63 s | 29.16 s |
| Kick | 9.65 s | 11.53 s | 12.04 s | 33.22 s |
| Glide | 11.58 s | 13.63 s | 14.05 s | 39.26 s |

In headless Play Mode with darts, Kick finished in 32.83 s, Sprint in 37.25 s (one reset) and Glide in 39.26 s. All three finished again after restart and forced falls. Placing the local runner at the finish first left it in sector 1. Placing it at each gate in sequence awarded a finish. Human timing, visual readability, camera clearance and controlled dart hits at takeoff and apex remain unverified.

## Validate before handing off

- Run each intended route through every sector, then complete uninterrupted races including the turns. Test both clean runs and disruptions. Verify all runners can finish, recover after falls and restart from the grid. Check that skipped gates cannot award a finish.
- Record sector and full-run times, misses and resets per profile. Compare the time saved by each shortcut with the cost of failure. If a route wins consistently, check distance, exposure, difficulty and carried momentum before changing global player physics.
- Use the unity-headless skill and both `-batchmode` and `-nographics` for Unity launches. Report any untested routes or visual checks. A successful simulation cannot establish camera readability, sign visibility or player feel.

## Maintain this guide

Update this file in the same change as any controller, course or related gameplay change. Keep it useful as a current reference.

1. Inspect the changed scripts, active settings, prefab and scene overrides. Check [movement state](Assets/_Project/Scripts/Player/MovementState.cs), [balloon state](Assets/_Project/Scripts/Player/BalloonState.cs), [camera](Assets/_Project/Scripts/Player/OrbitCamera.cs) and [moving platforms](Assets/_Project/Scripts/Player/CoursePlatform.cs) when relevant.
2. Replace outdated numbers and assumptions. Recalculate derived ranges and revisit example dimensions, recovery, combat, gate and AI guidance affected by the change.
3. Add or revise the relevant map subsection for new or changed routes, checkpoints, shortcuts, bots and intentional exceptions. Keep map-specific details separate from general rules.
4. Record what was checked and what remains unverified in the affected section. If the rules still apply, briefly document the impact checked. Remove superseded findings. Never claim a route is playable based on a formula alone.
