# Project instructions

Always run Unity headless with both `-batchmode` and `-nographics`, including through scripts and tools. Use the unity-headless skill for Unity launches. Ask before making a graphical exception unless the user explicitly requested one.

## Map design and maintenance

- Read [MAP_DESIGN.md](MAP_DESIGN.md) in full **before planning, designing, generating, editing, balancing or reviewing any map, level, track, route or obstacle**. This includes greyboxes, scene generators and design-only proposals.
- Also read it before changing anything that can affect traversal or racing. This includes player controls, movement, colliders, camera, balloons, combat, platforms, AI navigation, race rules, spawns, checkpoints and respawns.
- **Update MAP_DESIGN.md in the same change** whenever the player controller, level design or related gameplay changes. Follow its maintenance checklist. Update affected values, rules and map notes, or record the verified impact if the guidance still holds. Never leave known stale measurements presented as current.
- Before finishing, report the guide changes, checks performed and any unverified assumptions. For read-only requests, report any needed updates without editing files.
