LocalPlayerInput samples Input System keyboard and mouse controls once per rendered frame.
WASD moves, mouse orbits, RMB aims and locks the cursor, Escape releases it.
Space jumps, Left Ctrl slides, Left Shift dives. LMB is reserved.
In development F3 toggles telemetry, 0–3 set the profile, Q pops, E adds and R resets.
Disable LocalPlayerInput to supply PlayerInputSnapshot directly to PlayerMotor.Simulate.
For replay restore the world and moving platform poses at each tick before simulating with replay enabled.
Present only the final state. PhysX queries are not deterministic across machines.
