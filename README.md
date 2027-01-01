<p align="left"><img src="https://github.com/user-attachments/assets/b4d87404-7104-41db-a84b-189034016fcf" width="192" alt="Deft Hands logo"></p> 

# Deft Hands

## Features

- **Mouse rotation:** turn the item in your hand any way you want by moving the mouse
- **Predictable rotation:** items turn, roll and tilt around level axes, following the deck on a boat
- **Push and pull:** scroll to move the held item closer or farther
  - Compasses, including the sun compass, can be pulled right up to your face, so it is easier to determine local noon
- **Extended small items rotation:** turn a small item to the side, push or pull it to switch it to the extended state, where it gets full freedom of movement, like big items
- **Reworked item placement on furniture:** a more precise way to place items on tables, shelves and other furniture, with full rotation
- **Improved wall attachment system:** the held item moves aside to clear the view, with the ability to set the rotation and depth of the item you hang
- **Compass course alignment:** turn a compass lying on deck to the boat's course, or keep the one in your hand on course while you carry it or put it on a table
- **Weight simulation:** heavier items take a moment to get going and drift to a stop when you turn them
- **Controller and Steam Deck support:** control the held item with the triggers and the right stick

The game's own scroll rotation stays available and can be turned off in the settings.

Highly recommended to use together with **[Keevi Fixes](https://github.com/KeeviDev/SailwindKeeviFixes)** for a better experience.

## How to use

| Key | Action | What it does |
|---|---|---|
| `Left Alt` + mouse | Mouse rotation | Rotate the item you hold, including while you place it on furniture or hang it on a wall |
| `Q` + mouse | Secondary mouse rotation | Rotate the item on the secondary axis, following the mod's configuration |
| `Scroll` | Held item distance | Push the held item farther or pull it closer |
| `Left Alt` + `Scroll` | Wall attachment depth | While you hang an item, hang it deeper in or farther out |
| `MMB` | Reset | Reset the orientation and state of the held item |
| `Left Alt` + `LMB` / `F` | Pick up in place | Pick up an item keeping its rotation, and its depth if it hangs on a wall |
| `RMB` / `R` on a compass | Course alignment | Lock the compass in your hand to the boat's course, or align a compass lying on deck |

*LMB — left mouse button, RMB — right mouse button, MMB — middle mouse button (press the scroll wheel)*

You can change every key in the settings, set key combinations instead of single keys, and swap the turn and roll axes.

### Controller

| Xbox | PlayStation | Action | What it does |
|---|---|---|---|
| `LT` + right stick | `L2` + right stick | Rotation | Rotate the item you hold, including while you place it on furniture or hang it on a wall |
| `RT` + right stick | `R2` + right stick | Secondary rotation | Rotate the item on the secondary axis, following the mod's configuration |
| `LT` + `RT` +<br>right stick up/down | `L2` + `R2` +<br>right stick up/down | Held item distance /<br>Wall attachment depth | Push the held item farther or pull it closer; while you hang an item, hang it deeper in or farther out |
| `LT` + `X` | `L2` + `▢` | Reset | Reset the orientation and state of the held item |
| `LT` + `A` | `L2` + `✕` | Pick up in place | Pick up an item keeping its rotation, and its depth if it hangs on a wall |
| `B` on a compass | `⭘` on a compass | Course alignment | Lock the compass in your hand to the boat's course, or align a compass lying on deck |

The buttons follow the game's own controls, and you can pick others in the settings.

## Showcase

### Mouse rotation

https://github.com/user-attachments/assets/8a8e2b88-665e-4eac-9bf8-0687093ce38b

### Extended small items rotation

https://github.com/user-attachments/assets/d027433b-863d-4843-82c2-3b11dbc63bcb

### Reworked item placement on furniture

https://github.com/user-attachments/assets/28d2deea-64f0-4a98-9a29-e2ce27f3e684

### Improved wall attachment system

https://github.com/user-attachments/assets/95cb774e-72c4-4675-8cfc-b8b77351ba58

### Compass course alignment

https://github.com/user-attachments/assets/4a704c85-ac99-4b65-8965-8bd6be769b8a

## Compatibility

**Game version:** Sailwind 1.0.7 and newer

- Xbox and PlayStation controllers
- Steam Deck
- Sailwind Return to Main Menu
- NANDTweaks: its third axis rotation uses level axes too, and turns off together with "Legacy rotation control"

*The listed mods have dedicated support, but most other mods should work fine alongside Deft Hands.*

## Installation

**With a mod manager** (BepInEx comes along automatically):

- r2modman or Thunderstore Mod Manager: grab Deft Hands from Thunderstore.
- [Sailwind Mod Synchronizer](https://github.com/foxyv/SailwindModSynchronizer): add Deft Hands to a mod pack from the catalog and launch the game with that pack.

**By hand:**

1. Install [BepInEx 5](https://github.com/BepInEx/BepInEx/releases).
2. Extract the release zip into `Sailwind/BepInEx/plugins`.
3. Set sail.

## Settings

Tweak everything in `BepInEx/config/com.keevi.defthands.cfg`, or in-game with [Configuration Manager](https://github.com/BepInEx/BepInEx.ConfigurationManager).

| Section | Setting | Default | What it does |
|---|---|---|---|
| Held Item Features | Legacy rotation control | On | Keeps the game's own scroll rotation alongside mouse rotation. Turn it off to disable the game's rotation completely and leave only mouse rotation. |
| Held Item Features | Mouse rotation control | On | Rotate the item in your hand by moving the mouse while the modifier key or the secondary rotation key is held. |
| Held Item Features | Push/pull control ¹ | Scroll | Scroll moves the held item closer or farther, or only together with the modifier key (Scroll With Modifier Key Only). |
| Small Item Features | Compass course alignment | On | Press RMB on a compass you hold to keep it on the boat's course, or on one lying on deck to turn it to the course. |
| Small Item Features | Extended small items rotation | On | Turn a small item to the side, push or pull it and it gets full freedom of movement, like big items. |
| Small Item Features | Neat item placement | On | Reworked, more precise placing of items on furniture, with full rotation. |
| Wall Attachment Features | Easy wall hanging | On | Items hang exactly at the point where you look, and the item in your hand moves aside so you can see the spot. |
| Wall Attachment Features | Wall attachment depth | On | Scroll with the modifier key to hang items deeper in or farther out. |
| Wall Attachment Features | Wall attachment rotation | On | Roll the items you hang to hang them at an angle. |
| Wall Attachment Features | Wall attachment tilt ² | On | Hold the secondary rotation key to tilt the items you hang any way. |
| Wall Attachment Features | Wall attachment top arrow | On | An arrow by the preview shows which way the top of the item you hang faces. |
| Held Item Configuration | Heading stabilization | Off | Items you carry keep facing the same way, in the world or on deck, when you turn around. |
| Held Item Configuration | Horizontal stabilization | On | Items you carry keep facing the same way, in the world or on deck, when you look up or down. |
| Small Item Configuration | Keep extended state ³ | Off | Small items no longer go back into your hand after a few seconds without rotation. |
| Small Item Configuration | Keep placement rotation ⁴ | Off | Items turned on furniture keep their rotation when you look away, drop them or put them away. |
| Small Item Configuration | Placement reach ⁴ | 1.8 | How far from you furniture can be to place an item on it, in meters (1.2–1.8). |
| Wall Attachment Configuration | Wall attachment reach ² | 1.1 | How far from the held item a wall can be to hang the item on it, in meters (0.3–1.8). Move the item farther from you to reach farther. The game's default is 1.3. |
| Item Rotation Configuration | Keep legacy rotation level | On | "Keep rolling level", "Keep tilting level" and "Keep turning level" also apply to the game's own scroll rotation and NANDTweaks' third axis. |
| Item Rotation Configuration | Keep rolling level | On | Items roll around a level axis, following the deck on a boat, so rolling doesn't depend on where you look. |
| Item Rotation Configuration | Keep tilting level | On | On a boat, items tilt around an axis level with the deck instead of with the horizon. |
| Item Rotation Configuration | Keep turning level | On | Items turn around the vertical, or the deck's vertical on a boat, so turning doesn't depend on where you look. |
| Item Rotation Configuration | Lock tilt | On Secondary Rotation | Up/down movement doesn't tilt items while you hold the secondary rotation key (On Secondary Rotation) or only the modifier key (Without Secondary Rotation). |
| Item Rotation Configuration | Rotation sensitivity | 2 | How fast items turn with mouse rotation (0.5–10). |
| Item Rotation Configuration | Switch turn/roll axes | Off | Left/right movement turns items around the vertical instead of rolling them, and rolls them while you hold the secondary rotation key. |
| Keys | Reset orientation key | MMB | Sets the held item straight again, also on furniture or a wall; a small item returns to its vanilla state in your hand. |
| Keys | Reset orientation with modifier key | Off | The reset key works only together with the modifier key. |
| Keys | Rotation modifier key | Left Alt | Hold it and move the mouse to rotate items; it is also used in the mod's other key combinations. |
| Keys | Secondary rotation key | Q | Hold it and move the mouse to turn items instead of rolling them, or to tilt an item you hang on a wall. |
| Keys | Secondary rotation with modifier key | Off | The secondary rotation key works only together with the modifier key. |
| Controller Settings | Controller type | Auto | The controller whose button names the hints and these settings show. |
| Controller Settings | Modifier button ⁵ | Default | Hold it and move the right stick to rotate items; it is also used in the mod's other button combinations. |
| Controller Settings | Reset button | Default | Press it together with the modifier button to set the held item straight again. |
| Controller Settings | Right stick rotation | On | Rotate the item in your hand with the right stick while the modifier or the secondary rotation button is held. Turn it off to use the game's own rotation with the triggers. |
| Controller Settings | Rotation sensitivity ⁵ | 4 | How fast items turn with the right stick (0.5–10). |
| Controller Settings | Secondary rotation button ⁵ | Default | Hold it and move the right stick to turn items instead of rolling them, or to tilt an item you hang on a wall. |
| Axis Inversion | Invert hanging turn | Off | Reverses left/right turning of the items you tilt while hanging them. |
| Axis Inversion | Invert roll | Off | Reverses left/right rolling of items. |
| Axis Inversion | Invert turn | Off | Reverses left/right turning of the held item around the vertical. |
| Axis Inversion | Invert vertical | Off | Reverses which way up/down movement tilts items. |
| Weight Simulation | Rotation inertia | On | Heavy items take a moment to get going and drift to a stop. |
| Weight Simulation | Weight preset | Standard | How strongly items feel weighted while rotating. Standard is the full effect; Light is a much subtler version. |

¹ With "Mouse rotation control" off and "Legacy rotation control" on, push/pull always requires the modifier key, to leave plain scroll for the game's own rotation.

² "Wall attachment tilt" and "Wall attachment reach" require "Easy wall hanging" to be enabled.

³ "Keep extended state" requires "Extended small items rotation" to be enabled.

⁴ "Keep placement rotation" and "Placement reach" require "Neat item placement" to be enabled.

⁵ "Modifier button", "Rotation sensitivity" and "Secondary rotation button" require "Right stick rotation" to be enabled.

## Reporting bugs

Report bugs in the [Deft Hands post](https://discord.com/channels/898258030783791164/1553182644064227409) on the [official Sailwind Discord server](https://discord.gg/HM3TadVv3e), or [open an issue on GitHub](https://github.com/KeeviDev/SailwindDeftHands/issues). Describe the problem in detail and attach screenshots or videos that show the bug, and the logs.

## For mod authors

Deft Hands has an API that lets other mods adapt it to their items: see [API.md](https://github.com/KeeviDev/SailwindDeftHands/blob/master/API.md).

Current API version: 2

## License

Deft Hands, including all earlier versions, is released under the [MIT License with a No Paid Mods condition](https://github.com/KeeviDev/SailwindDeftHands/blob/master/LICENSE). You can use, change and share the code, also in your own game, free or paid, just keep the license text. The only thing you can't do is use it in a paid mod.

The Deft Hands name and logo are not covered by the license: please ask me before using them.
