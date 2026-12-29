# Controls

One verb: **swoop**. It dives at the thing that is marked and takes it. Hold it to go straight on to the next. With nothing marked it is a dive that turns into a skim. Near the den it lands. A tap is a whole swoop.

| What | Mouse | Keyboard | Gamepad | Touch |
| --- | --- | --- | --- | --- |
| Steer | the dragon flies towards the pointer (middle of the screen = straight on) | WASD or arrows | left stick | thumb anywhere on the left half |
| Swoop, grab, land in the den | left button | Space · J · Enter | A · right trigger | the big button, or anywhere else on the right |
| Flap (big flap with Proper wings) | Space · Shift · K (right button until you own fire) | Shift · K | B | small button |
| Fire (once owned) | right button · F | F | X | button |
| Roar (once owned) | middle button · Q · R | Q · R | Y | button |
| Lob (once owned) | E | E | either shoulder | button, while carrying |
| Slow down; perch when low; hang in the air with the cape | C | C · Ctrl | left trigger | button (with the cape) |
| Look around | | | right stick | |
| Camera distance | wheel · + and - | + and - | press right stick | |
| Menu | Esc · P | Esc · P | Start | top corner |

- **Space** is the flap while the mouse is steering and the swoop while the keys are. The scheme in use is whichever was touched last: a steering key switches to keys, moving the mouse a real distance (5 % of the screen) with no steering key down switches to the mouse. Mouse buttons work in both.
- Take off again after perching: steer up, flap or swoop.
- Settings: sensitivity, invert up and down, left-handed (touch sides swapped), hold to steer (the pointer steers only while the left button is held; a short click is the swoop).
- In scenes, menus and the den the swoop and flap buttons also mean "go on". What was held before the player got the wings back does not count until it is let go.
- Losing focus lets go of everything. Whatever is still held then has to be pressed again.
- Code: `Play/InputReader.cs` writes `G.In`. Touch rects there are screen pixels, origin bottom left; a rect of zero size is a button you do not own yet.
