![Sunset over Willow Valley](Package/banner.png)

# The Last Settlement

[**Download v1.1.0**](https://github.com/speccy88/TheLastSettlement/releases/download/v1.1.0/TheLastSettlement-1.1.0.tfmod) · [Mac bundle](https://github.com/speccy88/TheLastSettlement/releases/download/v1.1.0/TheLastSettlement-1.1.0-complet.zip) · [Release notes and checksums](https://github.com/speccy88/TheLastSettlement/releases/tag/v1.1.0) · [Guide en français](README.md)

**Keep the village fire burning for five nights.** You have three villagers, a damaged town hall and 150 seconds of daylight. You can spend the last of your stone on a watchtower or a drawbridge. Iris and Jo are stranded across the river. The raiders can cross that bridge too.

The first five nights take about 20 minutes. Defeat the siege chief and choose **Continue to Day 30** to keep your village, workers, supplies and battle damage. The village stays active while you explore the mine.

Single-player · English and French · Requires **Triforge** and **your own original copy of *A Link to the Past***. The same package completed the campaign on Triforge 1.11.0 and [1.13.0](https://github.com/Lejiww/Triforge/releases/tag/v1.13.0) on an Apple M2 Mac using the US game. The download includes the mod and its original audio. The engine and original game data stay on your computer.

## Start in English

1. [Get Triforge](https://lejiww.github.io/triforge/) and import your original game in the launcher. Create a separate profile for this mod. Leave other campaign mods disabled.
2. Drop [TheLastSettlement-1.1.0.tfmod](https://github.com/speccy88/TheLastSettlement/releases/download/v1.1.0/TheLastSettlement-1.1.0.tfmod) onto the launcher to add it to your library. In **My mods**, find **The Last Settlement**, choose **Install** and select your new profile. Start that profile. [Triforge’s installation guide](https://lejiww.github.io/triforge/play/installing-mods.html) covers both steps.
3. At the title screen, click **English** or press left or right. Press **Enter** or **Start** and choose one of three slots. In a running game, open the council and choose **Play in English**. You can switch languages without restarting.

**Mac shortcut** · After importing your original game, extract the entire [complete ZIP](https://github.com/speccy88/TheLastSettlement/releases/download/v1.1.0/TheLastSettlement-1.1.0-complet.zip) and open **Play.command**. It creates a dedicated profile and starts at the English title screen. This route requires Python 3.9 or newer and Triforge.app in Applications. `Jouer.command` opens slot 1 in the profile language. If you create the profile with this shortcut, it starts in French. `./Jouer.command --choisir` opens the slot picker through the title screen. Both shortcuts share the same three slots.

Use `./Play.command --install` to prepare the **The Last Settlement 1.1** profile for the launcher without starting a game. A new profile created this way opens in English. Existing settings and saves are kept. The supplied window preset is 1280 × 720 at 60 fps. To check startup and save recovery in a temporary profile, run `./Play.command --test`.

## Your first night

![Start beside the fire. Build a tower to the east and six palisades to the south, or a house and a gate.](Guides/first-night.svg)

**Try a layout on the map.** Stay near the fire on Day 1. Open the build wheel with **C** and select **First night plans** with **H**, the top button or **Y** on an Xbox controller. Preview either opening while the clock is stopped. Confirm each site separately. If a villager is crossing the site, **Let them pass** briefly resumes time. You can undo unfinished orders, leave partway through or build freely.

1. **Plan the southern defense.** Press **C** to open the build wheel. Press **Space** to freeze the clock. Put a watchtower just to your right and a line of six palisades across the road south of you. Together they cost all 12 wood and 4 stone you start with. Leave the gold entrance clear. **U** undoes the last unfinished order and returns unused materials.
2. **Get the tower firing.** Resume time. Rémi builds the plans. Approach a site and press **X** to help. When the tower is complete, stand next to it, select **Post a guard at this tower** and choose Silas. The first shot has to wait for him to reach his post.
3. **Restock.** Face a pine marked with gold corners, press **X** and stand still until the progress bar fills. Follow the green trail to the storehouse west of the fire. You can spend wood once it arrives. Keep one ration per villager for dusk. You start with eight.
4. **Check the scouts.** Press **R** to see the waves and their approach. Choose **Defend your posts** near dusk. Workers will stop gathering to defend the village. Daylight lasts 2½ minutes, followed by 30 seconds of dusk. Skipping ahead forfeits the remaining work time.
5. **Fight near the fire.** Hold **Z** to swing. Face a melee attacker and raise the shield with **A** just before impact for a perfect parry. Follow the edge markers for enemies outside your view. Step out of the chief’s red lane and strike when he’s stunned.

The fire starts at **300 HP**. When it reaches zero, choose **Retry Day** on the report and confirm to replay just that day. If you survive, the dawn report shows your losses and the next raid. Repair damaged defenses while you have daylight.

In a fight, **gold** numbers show damage to raiders. **Red** numbers show what you, your villagers or your buildings lost. Healing appears in green. Turn on **Reduced effects** to hide floating combat numbers.

**Another opening** · A house and a gate leave two new beds and enough time to rescue Maël at the southern wagon. Assign Maël to food, Alba and Silas to guard duty, then ring the bell before nightfall.

## Controls

These are the default physical buttons on an Xbox-style controller. Prompts change with your input device. Press **H** or open **Menu → Guide and controls** for help. The guide pauses the game.

| Action | Keyboard | Controller | Mouse |
|---|---|---|---|
| Move | Arrows | Stick or D-pad | Hold left toward your destination |
| Interact or confirm | X | B | Click the nearby target, prompt or choice |
| Cycle nearby targets | T | Hold X and tap RB | Scroll |
| Attack or go back | Z | A | Right click |
| Block or parry | A | X or LT | Middle button |
| Open or close build wheel | C or V | RB or RT | Build |
| First night plans | H on the wheel | Y on the wheel | First night plans |
| Pick a blueprint | Arrows then X, or 1–6 | Stick then B | Click an icon |
| Draw a wall | Hold X and move | Hold B and move | Drag with left button |
| Undo during placement | U | X | Undo |
| Pause planning or resume | Space | Back / View | Pause or Resume |
| Map and route | G | LB | Map |
| Pack and field journal | I or S | Y | Resource counters |
| Villagers | J | Wheel, left | Population counter |
| Bell and raid forecast | R | Wheel, up-left | Clock or Bell |
| Skip to dusk | N then X | Bell → Skip to dusk | Confirm at the bell |
| Council | Enter | Start | Menu |
| Save | K | Council → Save game | Menu → Save game |
| Campaign workshops | A in wheel | X in wheel | Workshops |

The build wheel and blueprint placement run at one-fifth speed until you pause them. The map, journal, council and character panels stop time. You can change music, valley sounds, effects and alerts independently, turn off guidance or reduce motion and flashes under **Settings**.

| Key | Blueprint | Wood | Stone | Build time with one fed builder |
|---|---|---:|---:|---:|
| 1 | Palisade | 1 | 0 | 4 s per tile |
| 2 | Gate | 3 | 0 | 8 s |
| 3 | Watchtower | 6 | 4 | 22 s |
| 4 | House | 9 | 2 | 24 s |
| 5 | Farm | 6 | 2 | 18 s |
| 6 | Drawbridge | 8 | 4 | 22 s |

## Explore Willow Valley

Open the **field journal** to choose an expedition, or use **G** and pin one of eight destinations. Follow the dots and look for the flag. A closed crossing brings the trail to the bank. With guidance enabled, deliveries, escorts and the trip home at dusk can temporarily take priority over your pin.

- **North** · Clear the vault in the mine to find the pickaxe and mallet. The mallet speeds up repairs. The pickaxe opens the amber stone northeast of camp. Use the lever for a shortcut home.
- **Northwest** · Look in Pine Shelter for a steel axe. It halves your chopping time.
- **South** · Rescue Maël and recover seeds to increase farm yields. Each new home houses two people.
- **East** · Build the drawbridge on the marked planks. Escort Iris and Jo to the fire and trade rubies for supplies. Keep the crossing open at dawn for convoys. Check the far bank before raising the bridge.

<details>
<summary>Campaign milestones and the final siege</summary>

| Day | What opens up |
|---|---|
| 8 | Bring the mallet back from the mine and build a forge. Temper your sword or sharpen tools for two rubies each. |
| 12 | Bring Iris home and put a mill on the riverbank. Route the water to the sawmill or millstone. |
| 15 | Survive two chiefs to earn the stone defense plans. |
| 20 | Build ramparts and a bastion. Its ballista fires without a guard. |
| 30 | Take companions through the hatch north of the fire. Leave defenders above, defeat the rift guards, seal all three stones and finish the siege. |

</details>

## Save and upgrade

The game saves every ten seconds of simulation, at dawn and on normal exit. **Save and return to title** lets you change slots. For a backup, close Triforge and copy the entire profile’s `saves` folder.

The Mac shortcuts create `~/Library/Application Support/Triforge/Profiles/the-last-settlement-1-1/`. On first setup, they copy recognized normal slots from the previous shortcut’s `the-last-settlement` profile and leave that profile intact. Quick states stay with their original version. Use `./Play.command --fresh` for the first launch to skip that copy. For a manually installed 1.0 profile, back it up before updating and keep a separate profile if you want to play [v1.0.0](https://github.com/speccy88/TheLastSettlement/releases/tag/v1.0.0). Older saves beyond Day 1 gain the new retry checkpoint at the next dawn.

## Build and test

Use the .NET 9 SDK and `./scripts/developper.sh tests` for the independent simulation suite. With Triforge installed and your own game imported, `./scripts/developper.sh publier` builds and verifies the mod in `dist/`. The [test report](TESTS.md) and [machine-readable results](tests/resultats.json) cover native playthroughs, timing and test limits. The [source archive](https://github.com/speccy88/TheLastSettlement/releases/download/v1.1.0/TheLastSettlement-1.1.0-sources.zip) contains the build inputs.

The 14 short effects are generated by [scripts/sons.py](scripts/sons.py). The three original musical cues and five ambient loops were generated with OpenAI Sound and mixed for the game. They are included as Ogg Vorbis files.
