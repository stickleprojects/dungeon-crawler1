# Decisions

New decisions go here, one line each, newest last: `- date: what, and why`. When this file passes about 100 lines, move it to `docs/archive/DECISIONS-to-<date>.md` and start a new one.

Earlier decisions: `docs/archive/DECISIONS-to-2026-12-23.md` and `docs/archive/DECISIONS-to-2026-12-27.md`.

- 2026-12-27: terrain (Kieron): a tile's passability and its look are separate, lava being only a style, so water or a cliff can also bar the way; each creature has one element (earth, air, fire, water, spirit), and a table in a config file says how much each terrain hinders each element, 0 (through) to 1 (cannot), between is slower. Agreed: fire bars all but fire and air; chasm all but air; water bars earth and fire; the hero is earth, the banshee spirit, the Shade fire, the Warden and Coffer earth. Mud is planned terrain.
- 2026-12-27: terrain, the agent's choices for Kieron to change: mud hinders earth and fire 0.5 and others 0; the table is in `balance.cfg`; the map layer is `terrain` with tile properties `terrain` and `style`; a tap on a tile that bars the hero does nothing, like a wall; a sword or fireball order walks to a standing spot when the target is beyond such a tile; nothing may be placed on terrain that bars it (checked as the world is made); slowing applies to walking, backing away, hops and separation pushes, not to shots.
- 2026-12-27: lava is drawn from the floor tile's shape in a generated pattern and glows by itself (the shader shows a marked pixel in its own colour), so it uses no light slot and lights nothing round it (the agent's choice).
- 2026-12-27: the live map is named the Proving Hall (Kieron): `sample-room.tmj` is now `proving-hall.tmj`, enlarged to 22 x 16 units (Kieron: the single room was too small to run around in). The layout is the agent's choice for Kieron to change.
