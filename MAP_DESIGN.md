# Map design guide

Use this guide for race tracks and movement challenges in `Assets/_Project/Scenes/`. Keep [PlayerMovementTest](Assets/_Project/Scenes/PlayerMovementTest.unity) available for isolated movement tests. Build a new track in its own scene unless revising an existing one.

## Design for racing and dart fights

Build around one shared racing line for all balloon counts. Keep the pack close enough to challenge the runner ahead while facing down the course. Give players room to pass, dodge, or take the opposite wall while keeping rival balloons in view. A race should offer repeat chances to shoot between checkpoints, including after the opening sprint.

Every race course must change direction. Sketch the centreline in plan view before building. Rotate sectors or bend the shared path through landmarks so that the start, checkpoints and finish never form a single straight run. Show the outgoing direction before each turn. Keep enough space to steer after a fast landing, and align the respawn view, bot steering and placement calculations with the route.

Treat each shortcut as a small route with a recognisable entrance, its own movement sequence and a clear exit. Time it from the same approach through the next shared deck, including setup and braking. A parallel beam that saves only a fraction of a second is a weak shortcut. Reward a difficult input, a narrow landing or a well-timed dive with a faster exit. Return the cut to the same landing or next obstacle, with a clear view between routes where possible. Avoid continuous parallel tracks, tall dividers and isolated paths for each balloon count. Vary how players tackle the same obstacle with speed, extra lift or a wall kick.

For a standard race, aim for about 60 seconds on the normal line and about 45 seconds with skilled execution. Time from GO to finish, excluding the countdown. Check both with the starting balloon count and ordinary controls. Record the effect of other counts, combat and falls separately. Validate the pace with human runs when available.

## Design a sector

1. Sketch the four start positions, shared route, firing opportunities, next checkpoint and recovery path first. Draw each route from the previous landing through the next turn. A jump that works from a standing start can fail at racing speed.
2. Give each split a visible choice before the takeoff. Show the destination, the relevant obstacle and where a miss leads. Use signs, shapes and edge markings alongside colour. Keep arrows and paint free of collision.
3. Make the main route viable after losing a balloon. Give each profile a local advantage and leave space to change lines without leaving the pack.
4. Rejoin before the timing line. Give players a readable, open approach to each merge and a stretch of shared running afterwards. Allow four runners to enter the opening straight and pass through merges without a single compulsory precision lane.
5. Place the next decision far enough beyond the landing for the runner to steer and the camera to settle. Check the fastest approach, including momentum from the previous sector.

| Route cue | Favoured profile | Design opportunity | Failure or alternate line |
| --- | --- | --- | --- |
| Red / street | 1 balloon | Long straights, slide ducts, fast outside turns | Wide bend around a narrow inside cut |
| Amber / technical | 2 balloons | Offset balconies, wall kicks, chained landings | Lower platform feeding back into the race |
| Blue / roofs | 3 balloons | High ledges, long gaps, elevated corner cuts | Drop to a playable lower route |

Use these cues for individual moves or short cuts along the shared route. A raised ledge can reward extra balloons while still allowing an expert wall kick. Test alternative solutions before blocking them. Preserve shortcuts that reward execution and still cross the required gates in order.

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
- All pistols can fire every 0.24 s while held, rounded up to the next render frame. A pop protects the victim from everyone for 0.8 s. Respawn protection is 2 s. The local pistol reaches 65 m. Shot assist uses a 4° cone with a 0.36 m allowance and 2.4 m maximum radius. Sliding draws targets 28% closer to the pack, diving trails them 0.65 m farther behind. Both use the existing low pose. An amber wedge signals incoming aim, a red one shows the hit direction. The camera briefly rolls on impact without changing movement input.
- A successful pop raises the shooter's ground running speed target by 1.5 m/s for 0.6 s with a 2 s cooldown. The three boosted targets are 15.5, 13.5 and 11.5 m/s for one, two and three balloons. No direct impulse applies to slides, dives or flight. Existing overspeed can carry through jumps and decays under normal drag. The table and fixed-count timings describe unboosted movement. Recheck approach speed and landing depth after shooting on a run-up.
- Bots scan within 45° of their running heading, require clear eye and muzzle lines and track for 0.35 s before firing. Sprint, Kick and Glide scan out to 32, 40 and 50 m respectively. They favour their current rival and Kick prioritises the last balloon. Tracking continues through post-hit protection. Cover breaks acquisition. Aim lags behind motion, then each shot uses the same assist as local fire with 6°, 5° or 4.5° maximum random error respectively. A low shooter adds 2° and a low target adds 4°.
- Losing the last balloon or falling below world Y −12 m starts a 3 s countdown for players and bots. The race clock continues. During the wait runners cannot move, shoot, be targeted, collect balloons or advance gates. They return to their current checkpoint (grid before the first gate). The player refills to three balloons and bots resume their preferred profiles. Keep recovery decks above the kill threshold and include the delay and lost distance when comparing shortcuts.
- Headless movement checks verified both respawns on tick 360 at 120 Hz, including a saved countdown restored halfway through a fall. The timer does not change live jump distances or speed settings.
- All 40 headless movement checks passed after the combat changes, including the three-balloon boost, its expiry into overspeed drag and restoring a boosted state. Across both race probes the shortest observed shot interval was 0.25 s at 60 fps and the shortest interval between pops on one runner was 1 s. These are observed intervals, not the configured minimums.
- Place checkpoint spawns on stable ground with clear headroom, camera space and enough run-up for the next obstacle. Test from rest after a fall. Avoid spawning directly in an unavoidable line of fire.

## Race logic and AI

For each track, document its sector axes, ordered gates, valid routes, spawn positions and bot actions. Check how placement is computed before adding switchbacks or paths that run backwards. A shortcut should save time through skill or risk while preserving checkpoint order.

### Rooftop Rush

- [RooftopRush](Assets/_Project/Scenes/RooftopRush.unity) has four clockwise sectors. Market, Foundry, Cranes and Terminal each use their own local +Z as forward and local X for lane position. The final gate is the finish.
- [RooftopRun](Assets/_Project/Scripts/Player/RooftopRun.cs) uses the player's start and looks up `Grid 1`, `Grid 2` and `Grid 4` under the start's parent. Preserve these names and references or update the lookup. Each gate's parent defines the bot's sector frame.
- Each sector spawns five optional pickups at local deck coordinates (X, Y, Z) from `PickupSites` in RooftopRun. Express (−15, 0, 52) is beyond the slide duct. Technical has Run-up (−2, 0, 35) and Crossing (2, 3, 89). Roofs has Launch (15, 0, 35) and Roof 2 (15, 6.2, 65). Move the sites with their decks if the layout changes.
- The local runner collects in the current sector when their feet are within the 0.85 m ring and between −0.1 and 1.5 m above the deck. Each pickup is available once per race, including across falls. T restarts the race and restores all pickups. Bots ignore them to preserve scripted takeoffs. The markers have no colliders and are excluded from dart targets.
- Headless pickup checks verified solid ground at all 20 sites, clearance from gates, full-count passes, misses, single collection and restart. The probe positioned the runner directly at test points. Human approaches, visibility and collection during combat remain unverified.
- Headless countdown checks verified all four runners returned to their grids after 3 s, a pickup stayed available at zero balloons, both deaths returned the local runner to checkpoint 1, a death at gate 2 did not advance it, and T restart cleared the timer. Countdown readability remains unverified.
- With continuous bot fire at 60 render frames/s and the local runner stationary, 16 shots produced 7 pops. Glide finished in 59.83 s with no resets, Kick in 67.53 s with two resets and Sprint in 76.08 s with three. After restart with darts disabled, Kick finished in 47.46 s, Sprint in 51.50 s and Glide in 60.08 s without resets. Check whether Sprint's one-balloon route is too exposed in human races.
- The runner's feet must cross the next gate within local X ±21, Y from −0.1 inclusive to 25 exclusive and Z from 0 inclusive to 12 exclusive. The gate also becomes the respawn point. Check all lanes, especially airborne skips. Placement uses gate order and local Z progress within the sector.
- [RooftopBot](Assets/_Project/Scripts/Player/RooftopBot.cs) has authored takeoffs, wall kicks, steering, slide windows and a final dive. Sprint takes street, Kick takes technical and Glide takes roofs. Each starts a sector with its preferred balloon count. Moving a pad, changing a sector transform or tuning movement can invalidate the inputs. Update and retest the affected sequences. New layouts need their own route data.

### Sky Drift

[SkyDrift](Assets/_Project/Scenes/SkyDrift.unity) follows three sector frames. Local +Z points along the sector and X measures lateral offset. Each new frame starts at the previous gate. The four grid slots are at Z 4, Y 0.015 and X −4.5, −1.5, 1.5 (player) and 4.5. Take the gates in order at local X 0, Y 0.015. Gate bounds, ranking by gate and remaining local Z, countdown and T restart follow Rooftop Rush. At checkpoint respawn the player camera turns to the next heading.

| Sector | World yaw | Fork Z | Main bend X | Gate Z | Exit |
| --- | ---: | ---: | ---: | ---: | --- |
| Lift Off | 0° | 124 | +14 | 184 | Checkpoint 1, turn 17° right |
| Double Drift | +17° | 144 | −16 | 204 | Checkpoint 2, turn 22° left |
| Summit | −5° | 166 | +15 | 226 | Finish |

- All counts share the 16 m decks, 6.04 m wall corridors and four main crowns. Jump beside a striped face and kick across to clear the 3.7 m rise at Z 44. Missed kicks have a retry floor. Ease off on the launch deck if carrying wall speed. Jump near Z 59 to the crown at Z 74. Double Drift adds a second crown at Z 92.6. Summit repeats the climb 84 m farther on at Z 128.
- [SkyRoute](Assets/_Project/Scripts/Player/SkyRoute.cs) places pickups at sector-local (−4, 0, 16), (4, 0, 16) and (3, 3.7, 53). [BalloonCrown](Assets/_Project/Scripts/Player/BalloonCrown.cs) preserves horizontal speed and launches to a 5, 8 or 11 m rise with one, two or three balloons held throughout flight. Only the marked caps bounce. Main caps are 13.5 m across. The Lift Cut cap is 9.2 m across. Ordinary movement, bounce settings and weapons are unchanged.
- Blue arrows lead around each fork on 10 m wide bridges. Jump the 6 m gap between the outside decks and follow the return bridge. Red marks the inside shortcuts. All paths reach the same timing deck 14 m before the gate. Keep sightlines across the gap. Missing a floating deck costs a fall and the standard 3 s countdown.
- Bots take the main route. Sprint and Glide approach one wall and Kick takes the other. They swap sides on Double Drift and the last climb. Glide jumps at Z 29 and kicks at 34, the others at 31 and 36. They converge near centre, brake before the crown jump, then steer through the bend in the sector frame. A bot making less than half a metre of forward progress in two seconds retries from its spawn.

**Shortcut notes** use distances forward from the fork in the table. X remains sector-local.

- **Slide Cut** at X −4. Dive into the intake, slide through the 1.22 m vent, then slide jump near 19 m over a 9 m gap. Use the narrow fin to jump back to the timing deck.
- **Lift Cut** at X +4. Control entry speed, jump near 5 m onto the small crown at 18 m and fly to the 3 m high perch from 26 to 42 m. A dive on the exit carries speed through the merge.
- **Kick Cut** at X −4. Jump near 9 m alongside the left sail, kick right near 14 m and steer onto the 3.4 m high transfer at X −1 from 24 to 41 m. Carry speed across the last gap.

**Headless timing checks** used the actual motor at 120 Hz without darts. Times are seconds from the player grid, including turns and shortcut approaches. Each row is an uninterrupted run at a fixed count without resets.

| Count and route | Lift Off | Double Drift | Summit | Total |
| --- | ---: | ---: | ---: | ---: |
| 3 main | 17.84 | 20.41 | 19.13 | 57.38 |
| 3 cuts | 15.05 | 17.78 | 16.63 | 49.46 |
| 3 cuts with timed dives | 13.34 | 16.46 | 14.38 | 44.18 |
| 2 main | 15.23 | 17.23 | 16.38 | 48.83 |
| 2 cuts | 13.21 | 14.93 | 14.48 | 42.61 |
| 1 main | 13.27 | 14.98 | 14.72 | 42.96 |
| 1 cuts | 11.93 | 13.71 | 13.62 | 39.25 |

The faster three-balloon run added dives about 10 m beyond each sector’s last shared crown and braked before the next precision jump. Diving immediately off the starting grid instead overshot the first crown in a separate trial. All counts cleared the main route and cuts from checkpoint starts. All nine pickup sites had ground.

With continuous bot fire in headless Play Mode at 60 render frames/s, a scripted local runner followed the main route without firing back. Bots fired 31 shots and popped 12 balloons. Sprint and Glide each removed all three local balloons in a pursuit. The local runner finished in 80.30 s after two resets versus 57.38 s without combat. Sprint, Kick and Glide each reset once and finished in 47.25, 56.33 and 73.44 s versus 43.08, 48.77 and 57.41 s without darts. These are single runs. Human pace, shortcut approaches with a speed boost, audiovisual cues and sightlines in live play remain unverified.

A second Sky Drift probe fired automatically when the local reticle acquired a target. It knocked out Sprint, hit Glide once and finished in 87.68 s with two resets. All bots finished both courses again. Earlier gate checks verified that skipping to the finish did not score, then cleared gates in order and verified respawn positions and camera headings at both checkpoints.

## Validate before handing off

- Race several runners together with darts enabled. Check whether a pursuer can see and hit balloons from normal racing positions on approaches, jumps and landings. Check the camera and muzzle separately. Include bots on the common line. Test breaking sightlines and evading with slides and dives. Record sustained opportunities or actual pops, and whether repeated hits prevent a runner finishing. Compare with a run without combat.
- Run each intended route through every sector, then complete uninterrupted races including the turns. Test both clean runs and disruptions. Verify all runners can finish, recover after falls and restart from the grid. Check that skipped gates cannot award a finish.
- Record sector and full-run times, misses and resets per profile. Compare the time saved by each shortcut with the cost of failure. If a route wins consistently, check distance, exposure, difficulty and carried momentum before changing global player physics.
- Use the unity-headless skill and both `-batchmode` and `-nographics` for Unity launches. Report any untested routes or visual checks. A successful simulation cannot establish camera readability, sign visibility or player feel.

## Maintain this guide

Update this file in the same change as any controller, course or related gameplay change. Keep it useful as a current reference.

1. Inspect the changed scripts, active settings, prefab and scene overrides. Check [movement state](Assets/_Project/Scripts/Player/MovementState.cs), [balloon state](Assets/_Project/Scripts/Player/BalloonState.cs), [camera](Assets/_Project/Scripts/Player/OrbitCamera.cs) and [moving platforms](Assets/_Project/Scripts/Player/CoursePlatform.cs) when relevant.
2. Replace outdated numbers and assumptions. Recalculate derived ranges and revisit example dimensions, recovery, combat, gate and AI guidance affected by the change.
3. Add or revise the relevant map subsection for new or changed routes, checkpoints, shortcuts, bots and intentional exceptions. Keep map-specific details separate from general rules.
4. Record what was checked and what remains unverified in the affected section. If the rules still apply, briefly document the impact checked. Remove superseded findings. Never claim a route is playable based on a formula alone.
