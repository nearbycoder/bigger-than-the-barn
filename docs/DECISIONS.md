# Decisions

- **Size is the only big number.** Length in metres (shown in chickens). Growth comes from what is brought home; money ("glint") buys upgrades.
- **One sea level.** River, lake and moat share y = 0, so one true planar mirror serves all water.
- **Everything placed is a prop, and most props can be stolen,** houses included. Scenery and loot are the same system.
- **Three dens** (oak hollow, river cave, the mountain's flank) are the same Bloodshot cave at three scales, so you see yourself outgrow each.
- **Ending: you give it all back.** Taking made you bigger, giving makes you smaller, through every scale, down to the first spoon on the first sill.
- **Nothing is ever taken from the player.** Being hit makes you drop what you hold where you are, and it stays there.
- **Moved to macOS for the finish.** Every script loads `tools/os.sh`, so the same commands work on Linux and on a Mac. Unity works in a copy (`tools/live.sh`), so nobody writes into a project that is importing.
- **No Linux toolchain package.** The Linux player is CoreCLR, it needs no cross compiler.
- **Instancing variants are kept in every build.** Houses, trees and loot are drawn with `RenderMeshInstanced`; Unity's stripping saw no scene that uses it and would have shipped an empty valley (`m_InstancingStripping: 2`).
- **The third den lies in a hillside.** It stood on the plain like a shoebox. The valley was regenerated with shoulders and a back for it; farm and town did not move.
- **The rock round a den stops counting once you have outgrown the cave** (5.3 times its scale). A dragon must always be able to get home, even when it no longer fits.
- **The barn can be flown into.** Its door is really open, so buildings near by are drawn from both sides instead of being closed with an invisible wall.
- **The first swoop of all goes to the spoon,** wherever the nose points (as long as it is ahead and in sight). A miss in the first ten seconds teaches the wrong thing.
- **Models are repacked for the builds** (`tools/pack.py`): 14-bit positions, 7-bit normals, differences instead of values. 28 % smaller to download, no visible change. The files in the repository stay as the workshop wrote them.
- **Packed web builds are cleaned of folder names** (`tools/webscrub.py`), because the compiler writes source paths into the code and a plain search cannot see into compressed pieces.
