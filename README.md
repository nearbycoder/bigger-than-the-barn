# Bigger Than the Barn

![A dragon the size of a chicken on a farmhouse windowsill, with a stolen spoon](press/card.jpg)

You are a dragon the size of a chicken, and everything you steal makes you bigger.

You start with spoons off a windowsill. Then the pie, the hen, the cart, the church bell, the church. There is one valley and it never changes size. You do, from forty centimetres to four hundred metres, until the barn that towered over you is something to sit on. It takes a few hours and it has an ending.

**[Play it in your browser](https://nearbycoder.github.io/bigger-than-the-barn/play/)** · [Website](https://nearbycoder.github.io/bigger-than-the-barn/) · [All downloads](https://github.com/nearbycoder/bigger-than-the-barn/releases/latest)

## Download

| | File | If it complains |
| --- | --- | --- |
| Windows 10 or later | [bigger-than-the-barn-1.0.1-windows.zip](https://github.com/nearbycoder/bigger-than-the-barn/releases/download/v1.0.1/bigger-than-the-barn-1.0.1-windows.zip) | Unzip it all first. **More info**, then **Run anyway** |
| macOS, Apple silicon | [bigger-than-the-barn-1.0.1-mac.zip](https://github.com/nearbycoder/bigger-than-the-barn/releases/download/v1.0.1/bigger-than-the-barn-1.0.1-mac.zip) | Open it once, then **System Settings**, **Privacy & Security**, **Open Anyway** |
| Linux, 64-bit | [bigger-than-the-barn-1.0.1-linux.zip](https://github.com/nearbycoder/bigger-than-the-barn/releases/download/v1.0.1/bigger-than-the-barn-1.0.1-linux.zip) | `chmod +x` the program |
| Android, 64-bit | [bigger-than-the-barn-1.0.1-android.apk](https://github.com/nearbycoder/bigger-than-the-barn/releases/download/v1.0.1/bigger-than-the-barn-1.0.1-android.apk) | Allow your browser to install apps |

The builds are not signed with a paid certificate, which is why they get asked questions. `SHA256SUMS.txt` is on the release page. No adverts, no purchases, no account, and nothing is sent anywhere. Progress is saved on your own machine, and can be copied out as text.

## Controls

| | Mouse | Keyboard | Gamepad | Touch |
| --- | --- | --- | --- | --- |
| Fly | point | WASD or arrows | left stick | left half of the screen |
| Swoop, grab, land | left button | Space or Enter | A or right trigger | the big button |
| Flap | Space | Shift or K | B | small button |
| Fire | right button | F | X | button |
| Roar | middle button | Q or R | Y | button |
| Throw home | E | E | a shoulder button | button, while carrying |
| Slow down, hover | C | C or Ctrl | left trigger | button |
| Menu | Esc | Esc or P | Start | top corner |

You begin with the first three. The rest have to be stolen for.

## How it was made

- **Unity 7** (7000.0.0b2) with the Universal Render Pipeline. The scene holds one object. Everything else is made by code when the game starts.
- **Every model is a text file.** Spoons, houses, hens and mountains are written as `.blood` sources in [`models/`](models) and built with [Bloodshot](https://github.com/anomalyco/bloodshot). There are no store assets and no generated pictures. The picture above is the same models, path traced: [`models/keyart`](models/keyart).
- **The rules know nothing about Unity.** Growth, prices, acts and the ending are plain C# in [`game/Assets/Rules`](game/Assets/Rules), and a robot plays them from the first spoon to the credits as three different people to check that nobody gets stuck.
- **Sound is synthesised** from the scripts in [`audio/`](audio).
- Twelve lighting techniques, with proof of each one switched on and off, are in [`docs/GRAPHICS.md`](docs/GRAPHICS.md). The game has the same switches under Graphics lab.

## Build it

You need Unity 7000.0.0b2 with the platforms you want. The scripts run on Linux and on a Mac (`brew install bash coreutils gnu-sed flock imagemagick ffmpeg`).

```sh
tools/check.sh                   # compiles all the code in seconds, without the editor
tools/bot.sh                     # the robot plays the rules
models/build.sh farm hen cow     # rebuilds models (needs a Bloodshot checkout, see docs/MODELS.md)
tools/build.sh linux             # a playable build
tools/release.sh 1.0.1           # every platform, packed
node site/build.mjs              # fills the website with pictures and true file sizes
```

## Licence

MIT, see [LICENSE](LICENSE). Where everything came from is in [CREDITS.md](CREDITS.md).

This is one of [eight games](https://nearbycoder.github.io/numbers-go-up/) made the same morning.
