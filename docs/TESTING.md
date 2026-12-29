# Testing

The game can play itself. The kit's autopilot (docs/kit/tests.md) runs the script, `Scripts/Dev/Pilot.cs` adds this game's words, `Scripts/Dev/Pilot.Brain.cs` is the player. It is in every build and costs nothing until a script is given.

| I want | Command |
| --- | --- |
| Does it compile (seconds, no Unity) | `tools/check.sh` |
| Does it compile with the editor code and the kit | `tools/qa/full.sh` |
| One picture now, no build needed | `tools/look.sh "until ready; act 3; goto town; wait 1; shot town; quit"` |
| The same from the built game | `tools/play.sh "until ready; act 3; goto town; wait 1; shot town; quit" 1280x720` |
| Every shader for errors | `tools/look.sh --shaders` |
| The whole game, start to credits | `tools/play.sh "until ready; new; speed 20; until credits; state; quit" build/shots/whole --fresh --limit 5400` |
| Half an hour of play, looking for leaks | `tools/play.sh "until ready; act 3; soak 30; state; quit" build/shots/soak --fresh --limit 2700` |
| Saves | `tools/qa/saves.sh` |
| The standard pictures | `tools/shots.sh` |
| Proof of the twelve graphics techniques | `tools/proof.sh` |
| The web build | `node tools/webtest.mjs build/web build/shots/web --test "until ready; new; play 20; shot web; state; quit" --reload` |
| Web frame times | `node tools/perf.mjs build/web build/shots/perf --test "until ready; act 3; goto town; play 20; state; quit"` |

`tools/play.sh` runs on a private, invisible screen with the real graphics card, without sound. It takes the newest build in `build/out/linux` or `build/out/dev`. `tools/look.sh` starts the editor, so only one can run at a time. In a browser, put `?test=<script>` behind the address.

Exit codes: 0 good, 1 errors, exceptions or a failed step, 124 hung. The log has `TEST ready`, `TEST report {json}` and `TEST done`.

## Words

Commands end with `;`. The kit's own words work too: `until x>=3 60`, `expect x==2`, `wait`, `click`, `press`, `pad`, `shot`, `rec`, `log`, `repeat`, `quit`.

**Whole game**

| Word | |
| --- | --- |
| `until ready` | the title is up (180 s at most) |
| `new [skip]`, `continue` | start, or go on from the save. `skip` skips the opening |
| `title`, `reload` | back to the title from the same state; load the scene again |
| `play 30` | the pilot plays for 30 s of game time |
| `until act 3`, `until shed 2`, `until size 40`, `until credits` | the pilot plays until then |
| `playto grabs>=5 [game minutes] [real minutes]` | the same for any watch |
| `soak 30` | plays for 30 real minutes and compares memory and object counts |
| `speed 20` | 1 to 20. Fixed small steps and fewer pictures, so flying and physics stay true |
| `only barn`, `only off` | the pilot goes for this thing and nothing else, for films |
| `trace 5` | says every 5 s in the log what the pilot is after |
| `clumsy 1` | a worse player: late turns, missed marks |
| `off` | lets go of the controls |

**One button**: `steer x y`, `flap`, `roar`, `lob`, `swoop`, `fire`, `hover`, `ok`, `back`, each with seconds if held. `pick <words on a button>`.

**State**: `size 12`, `give 5000` (glint), `own all`, `own claw1`, `disown claw1`, `act 4` (jumps there with a fair size and upgrades), `shed <skin id>`, `hoard 40`, `style cosy` (gleaming, cosy, delicious), `wake`, `skipscene`, `credits`.

**Where and how it looks**

| Word | |
| --- | --- |
| `goto town [yaw] [up]` | farmhouse, sill, barn, farmyard, town, castle, lake, den0 to den2, mother, or a spot's id |
| `den`, `leave` | fly in, fly out |
| `look x,y,z,yaw,pitch,fov` | free camera. With `@` in front: right, up, ahead of the dragon in body lengths, yaw 180 looks back at it |
| `follow` | the game's camera again |
| `freeze [0]` | the world stands still |
| `hour 17.5`, `hour -1` | sets the time, or gives it back |
| `mood storm` | weather by name |
| `backlit [degrees]`, `shallows x z` | turns the dragon to the sun; puts it at the water's edge |
| `lab 9 0` | graphics technique 9 off. 1 to 12, `all`, or noise normal rough occlusion shadows subsurface reflection caustics rim fog bloom aces |
| `tier 0` to `tier 3` | quality |
| `ui 0`, `text 1.5`, `music 0` | hides the screen's writing; text size; the game without its music, for films |
| `show barn [turn pitch back]`, `show off` | one model alone |

**Checks**: `save`, `export` (writes the save as text, mangles it as a chat would, reads it back, compares), `fpsclear`, `state` (prints everything below).

## What a script can wait for or expect

ready credits title playing paused busy inside, size act sheds glint perSecond minutes owned give load, marked target mode pos goal doing, grabs deliveries bought cues milestones, props drawn triangles tier hour skin den, saved recovered why away, fps frame, taps untaken, stuckTimes stuck.

Yes or no values stand alone: `expect saved`, `expect !recovered`. No spaces around `>=`.

- `milestones`: when each upgrade, skin and act came, in minutes of play. Read this to judge the pace.
- `taps`, `untaken`: upgrades the pilot bought by pressing the thing in the den, and those where the press did not work and it had to buy them directly. `untaken` should be near 0. If it is not, the den has a problem that a player would have too.
- `stuck`: nothing gained in three minutes of play: where, when, and what the pilot was trying to do. This counts as an error, then the pilot moves on. Always worth a look.

## Saves

Tests never touch a real save: saving is off while a script runs, unless the game is started with `-save` (browser: `&save=1`). `--fresh` also gives `play.sh` an empty home for that run.

`tools/qa/saves.sh` starts the game once per case in a private home: write, load, export, a cut-off file, one wrong byte, both copies damaged, a save from a newer version, a save from an older one. It checks that the backup is used and that a file the game cannot read is kept beside the new one.

By hand on the web: `node tools/webtest.mjs build/web build/shots/web --query "save=1" --test "until ready; new skip; size 3; save; quit" --reload --then "until ready; continue; expect size>=2.9; quit"`.

## Pictures

- `tools/qa/shots.txt`: `name | size | script`. `tools/shots.sh a3_town a3_den` takes only those. Result: `build/shots/set` and `sheet.jpg`.
- `tools/qa/proof.txt`: one scene and camera for each technique. `tools/proof.sh 6 9` takes only those. Result: `docs/graphics/NN-name-{on,off}.jpg` and `docs/GRAPHICS.md` with the measured difference. Below 0.35 percent the script fails, because then nobody can see it. Move the camera first, then suspect the shader.
- Both take `--editor` when there is no build.
- Finding a camera: `tools/look.sh --views "a=-20,14,-60,20,-8,50 b=@1.4,.3,1.6,200,-4,40" --act 3 --dragon 9 --at town`.

## Frame times

`F3`, or `-fps` at start, shows frames per second, the slow 1 percent and the hitches. It reads the wall clock, so it is right during tests as well. In code: `FpsMeter.Fps`, `FpsMeter.At(.99f)`, `FpsMeter.Hitches`, `FpsMeter.Json()`. Measure at `speed 1` with `fpsclear; play 60; state`: at higher speeds pictures are skipped and the numbers mean nothing. The machine must be otherwise idle.

## When the kit changes

`tools/check.sh` reads the kit from `build/ref/Kit.Runtime.dll`. After changes in `game/Assets/Kit/Runtime` run `tools/qa/kitref.sh`, or `check.sh` reports errors that are not there.
