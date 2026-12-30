![Sunset over the settlement](Package/banner.png)

# The Last Settlement

[**Download the mod**](https://github.com/speccy88/TheLastSettlement/releases/download/v1.0.0/TheLastSettlement-1.0.0.tfmod) · [Release files and checksums](https://github.com/speccy88/TheLastSettlement/releases/tag/v1.0.0) · [Guide en français](README.md)

Iris and Jo are stranded across the river. Repair the drawbridge and they’ll have a way home. Leave it down and raiders can cross too. Can you get everyone back before nightfall?

**The Last Settlement** is a single-player survival and village-building mod for Triforge. The game is in **French**. Start with three villagers, a damaged house and one fire to defend. The first five nights take about 20 minutes. Win and you can carry the same village, supplies and damage into a 30-day campaign.

## Install

You need **Triforge** and **your own original copy of *A Link to the Past***. The release was tested with Triforge 1.10.1 (API 14.33) on an Apple silicon Mac using the US version of the game. The download contains no ROM or base-game assets.

1. Import your original game into the Triforge launcher and create a separate profile for this mod. Leave other campaign mods disabled.
2. Download [TheLastSettlement-1.0.0.tfmod](https://github.com/speccy88/TheLastSettlement/releases/download/v1.0.0/TheLastSettlement-1.0.0.tfmod). Install it with the launcher or put the intact file in that profile’s `Mods` folder.
3. Launch the profile. Press **Enter** or **Start**, then choose an empty save slot. Press **H** for the in-game guide.

**Mac shortcut** — The [complete ZIP](https://github.com/speccy88/TheLastSettlement/releases/download/v1.0.0/TheLastSettlement-1.0.0-complet.zip) includes the same mod plus a launcher script. Extract the whole folder first. With Triforge installed, the original game imported, and Python 3.9 or newer available, run `./Jouer.command --choisir` in that folder to choose a colony. Double-clicking `Jouer.command` takes you straight to the first slot. The script creates a dedicated profile and leaves your other profiles alone.

## Before nightfall

Take a few steps to a pine tree. When gold corners appear around it, press **X** on the keyboard. Stay still until the work is finished, then carry the logs to the storehouse left of the campfire. Only delivered supplies count.

A watchtower and six sections of palisade will use all 12 wood and 4 stone you start with. Place the tower just east of the hero, fence off the southern approach and assign Silas to guard duty under **Habitants**. A tower needs an archer at the post to shoot. Save one ration per villager for dusk.

Prefer to explore? Follow the path south to find Maël, or repair the bridge to the east and bring Iris and Jo home. Check who is still across the river before raising the bridge. Villagers keep working and the fire can still come under attack while you are underground.

## Controls

| Action | Keyboard | Xbox-style controller |
|---|---|---|
| Move | Arrows | Left stick or D-pad |
| Interact, confirm | X | B |
| Cycle nearby targets | T | Right stick click |
| Attack, cancel | Z | A |
| Shield | A | LT or X |
| Build wheel | C or V | RT or RB |
| Draw a fence | Hold X and move | Hold B and use the D-pad |
| Inventory | I or S | Y or Back |
| Pause and plan | Space | Start → Planifier à l’arrêt |
| Recall workers | R | Upper left of the wheel |
| Map | G | Start → Carte des expéditions |
| Save | K | Start → Sauvegarder |

When the fifth night ends, choose **Poursuivre** to keep the settlement or **Rejouer** for another run. The game saves to the active profile every ten seconds of simulation, at dawn and on normal exit. Back up the entire `saves` directory with the game closed.

## Build and test

The source ZIP and Git checkout contain the code, original effects and artwork, data, tests and build scripts. The compiled mod is a separate [release download](https://github.com/speccy88/TheLastSettlement/releases/latest).

Run `./scripts/developper.sh tests` with the .NET 9 SDK for the standalone simulation suite. To build the mod on macOS, install Triforge, import the original game and run `./scripts/developper.sh publier`. The verified package goes in `dist/`. See the [test report](TESTS.md) for the native playthroughs, timing and limitations.
