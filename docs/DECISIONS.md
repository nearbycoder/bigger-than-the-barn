# Decisions

- **Size is the only big number.** Length in metres (shown in chickens). Growth comes from what is brought home; money ("glint") buys upgrades.
- **One sea level.** River, lake and moat share y = 0, so one true planar mirror serves all water.
- **Everything placed is a prop, and most props can be stolen,** houses included. Scenery and loot are the same system.
- **Three dens** (oak hollow, river cave, the mountain's flank) are the same Bloodshot cave at three scales, so you see yourself outgrow each.
- **Ending: you give it all back.** Taking made you bigger, giving makes you smaller, through every scale, down to the first spoon on the first sill.
- **Nothing is ever taken from the player.** Being hit makes you drop what you hold where you are, and it stays there.
- **Moved to macOS for the finish.** Every script loads `tools/os.sh`, so the same commands work on Linux and on a Mac. Unity works in a copy (`tools/live.sh`), so nobody writes into a project that is importing.
- **No Linux toolchain package.** The Linux player is CoreCLR, it needs no cross compiler.
