# Contract: how the pieces of Bigger Than the Barn fit

You are a dragon the size of a chicken, and everything you steal makes you bigger. Premise, acts and ending: `~/idle8/kit-bigger-than-the-barn/GAMES.md` entry 1. Bar, twelve graphics techniques, fun rules, done list: `BRIEF.md` in the same folder (read it). Unity 7000.0.0b2, URP 17.7, Input System 7, UI Toolkit, desktop CoreCLR, Web and Android IL2CPP. `game/Assets/Kit` is a shared library (saves, juice, balance bot, build scripts); use it, do not edit it.

## Rules of the road
- One owner per file or folder (the `OWNER:` note at the top of each file, and your task). Never edit someone else's file: message the need in your final report, or add what you need in your own file as a partial/static helper. New files go in your own folder.
- **Public signatures in the stub files are the contract. Keep them.** Add as many members as you like.
- Everything is made in code at run time; the scene holds one `Game` object. No prefabs, no assets made by hand in the editor.
- `tools/check.sh` compiles everything in 3 to 5 seconds without the editor. Run it often, and leave the tree compiling. If someone else's half-written file breaks it, use `tools/check.sh YourFile.cs` to see only your errors. **Only the integrator starts Unity** in `game/`. If you must see your work running, use your own copy: `cp -a --reflink=auto game ../bttb-<you>-proj` is NOT allowed unless your task says so (memory is shared by four games).
- No git commands. No questions. Decide and note it in your report.
- No allocations per frame in hot paths (web has a slow GC). No LINQ, no string building per frame. No `System.Threading`. No reflection tricks that IL2CPP strips. Shader target 3.5 (WebGL2): no compute, no structured buffers, no geometry shaders; at most 14 samplers.
- Code style: compact C#, a `/// <summary>` that says what a class is for in plain words. British spelling in player-facing text. Player-facing writing is short, dry, warm, specific. No em dashes.

## Scale is everything
`G.S` is the dragon's length in metres now: 0.4 (chicken) to 420 (valley). Everything that is a distance near the dragon must be written in body lengths and multiplied by `G.S`: camera distance, near and far planes, shadow distance, fog density, particle size, flight speed (`Sim.SpeedOf`), grab radius, wind sound, footfall. The valley itself never scales. One metre is one metre.

## Frame order
`InputReader.Update` (-100) writes `G.In` → `Dragon.Update` (0) moves → `Cam.LateUpdate` (100) → rig, labels, `Props` draw calls in LateUpdate (200). Set with `[DefaultExecutionOrder]`.

## Geography (metres, x east, z north; farmhouse door at the origin; water level y = 0 everywhere)
| Place id | Where | What |
| --- | --- | --- |
| farmhouse, sill | (0,0), front (+Z of the model) faces SOUTH (world -Z): yaw 180 | the start: open window sills with spoons and pies. `sill` is the exact start sill |
| farmyard, barn | r 90; barn (62, 28) | barrows, hens, hay, cows; ground y about 6 |
| den0 | (-42, -34) | hollow in a bank under the big old oak, mouth facing the farmhouse, cave scale 0.45 (dragon .4 to 6 m) |
| den1 | (150, -330) | cave in the river bluff, mouth facing the river and town, scale 4 (dragon to 25 m) |
| den2 | (-120, 900) | bowl in the mother's flank, open to the south, scale 34 (dragon to 420 m) |
| town | (460, -80), r 170, on both banks | market square, church, houses, bridge over the river, mill at (330, 130) |
| river, lake | river enters NW (-1500, 1500), runs past the farm's east side through the town, into the lake at (560, -900) r 450 | slow, flat, y = 0, 25 to 60 m wide |
| castle | (-720, 680), on a crag, plateau y 95, r 170 | keep, walls, towers, gatehouse, tents outside |
| mother | body (150, 1400) about 1300 x 700, height 420; head at (560, 1010) chin on the ground facing south; tail runs west along (-900, 1250) | a mountain that is a curled, sleeping dragon |
| abbey (-350, -1150) · viaduct (1150, 300) running x · stonering (900, -350) · windmill (-260, 190) · snowcap (-1450, -900) | | landmarks |
The rim is a ring of real mountains from r 1650 outwards, up to 600 m. Beyond r 1950 a soft wind turns the player back.

## Models and materials
`Models.Get("barn")`, `Models.Spawn(...)`, format in `Core/Models.cs`; materials by name in `docs/mats.txt`; full list in `docs/MODELS.md` (being made right now: write code for all of them, a missing model is only a warning). Texture sheets (being made): `Assets/Art/Surface.png` (24 layers, RGB detail around mid grey, A height), `Bump.png` (RG normal, B AO, A roughness), both Texture2DArray after import, order = `Mat.Layers`; `Noise.png` (R soft fBm, G fine fBm, B cells, A blue noise), `Water.png` (RG normal, B height), `Caustics.png`, `Env.png`. Loaded with `Refs` (Render/Refs.cs, render agent).

## The dragon
Unit length 1.0 nose to tail, rest pose facing +Z, origin at the chest, wings spread level. After packing, x is mirrored: **the dragon's left is -X in Unity**. Joints (right side, mirror x for the left): pelvis (0,0,-.06) chest (0,.01,.08) neck1 (0,.04,.15) neck2 (0,.085,.21) head (0,.12,.27) snout (0,.105,.40) jaw (0,.095,.285); tail z -.12 -.22 -.33 -.44 -.54 tip -.60, y 0; wing: shoulder (.055,.05,.10) elbow (.20,.07,.06) wrist (.36,.08,.13) tips f1 (.72,.07,.06) f2 (.64,.06,-.14) f3 (.47,.05,-.24), root end (.05,.02,-.14); hind leg hip (.05,-.03,-.07) knee (.075,-.08,-.04) ankle (.07,-.13,-.09) toes (.07,-.15,-.03); fore leg shoulder (.045,-.03,.09) elbow (.06,-.08,.06) paw (.055,-.125,.10). Nodes: body, jaw, wing_l, wing_r, horns, eye_l, eye_r, lid_l, lid_r. Wearables are separate models in the same space: colander goggles scarf bags collar cape tailvane crownhat taillamp plates (names = upgrade ids).

## Cues (`Bus.Raise(name, place, size, k)`)
flap · bigflap · swoop (dive starts) · grab · grabbig (thing over half your size) · miss · tooheavy · deliver (once per load) · clink (each thing landing on the pile) · coin · levelgrow (you grew past a comparison) · land · takeoff · skim (repeats while skimming) · splash · tumble · bonk · lob · catch · swallow · fire (repeats while breathing) · ignite · brazier · cook · roar · cough · ring (bell collar) · gust · break (thing smashed) · leaves (flew through a tree) · dust · footfall · purr · meow · bark · cluck · moo · baa · oink · honk · caw · scream (comic) · cheer · bow · arrow · broom · buy · refund · nope · open · close · hover (ui) · tick · dig · find · act (act title) · shed · skinrip · wake (mountain) · rumble · breath (mother) · giveback · window (a light comes on) · spoon · credits.

## Who listens to what
Sound and Fx to `Bus.Cue`; Cam shakes on big cues; Hud shows `Bus.Line`; Story listens to `Sim.On` and drives acts; Folk react to cues near them.

## Autopilot and test hooks (Dev/Pilot.cs)
Started by `-test "<script>"` on desktop or `?test=<script>` on the web. Script words end with `;`. It prints `TEST ready`, `TEST shot <name>`, `TEST report {json}`, `TEST done` with Debug.Log, which `tools/webtest.mjs` understands. `Pilot` steers by writing `G.In` like a player.

## Added 10:25: the kit's autopilot
`game/Assets/Kit/Runtime/Test` (namespace `Kit.Test`, class `Autopilot`) with `tools/play.sh`, `tools/shot.sh`, `tools/webtest.mjs`: waiting, clicking, shots, films, speed, reports. Read `docs/kit/tests.md`. `Dev/Pilot.cs` registers this game's words with `Autopilot.Watch` and `Autopilot.Step` and brings the player that knows how to fly; it does not reinvent the rest.
