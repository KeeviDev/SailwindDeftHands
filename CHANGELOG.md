# Changelog

## [2.1.0] - 2027-01-01

### Added

- **Controller and Steam Deck support:** two ways to control the held item with the triggers and the right stick (new "Controller Settings" config section)
- **Axis snapping:** makes it easier to rotate items on one axis only, ignoring slight movement on the other axis
- Support for Sailwind Return to Main Menu mod

### Changed

- **New Q hotkey replaces Alt + RMB for rotating items on the other axis:** "Axis swap key" is now called "Secondary rotation key" and is reset to Q; to go back to Alt + RMB, set the key to Mouse1 and turn on "Secondary rotation with modifier key"
- Vanilla scroll rotation of big items now uses the same level axes as mouse rotation, so it no longer depends on where you look (can be turned off with the new "Keep legacy rotation level" option)
- Vanilla Q + scroll now turns small items too, by switching them to the extended state if "Extended small items rotation" is enabled
- "Extended small items rotation" no longer needs "Mouse rotation control" enabled
- A small item in your hand now tilts the vanilla way when you move the mouse up or down, without switching to the extended state
- Weight simulation now counts the contents of containers
- Controls hints of an item now hide when you look at it up close with empty hands
- Small items can now be pulled as close as they start in your hand
- API for other mods is now version 2, see [API.md](https://github.com/KeeviDev/SailwindDeftHands/blob/master/API.md):
  - New "HidesCloseHints" rule: lets a mod keep the hints of its item visible up close
  - New "StickRotation" feature for "IsFeatureOn", and the existing rules and events now cover the controller too
  - "HandleRotation" now gives degrees, with the player's sensitivity included, instead of mouse movement
  - Controls hints now leave out the features that the rules of an item turn off, and hide while "UsesKeys" is on

### Fixed

- Fixed mugs, the bucket, and pots in your hand suddenly jumping when you tilt them steeply (vanilla bug)
- Fixed an unneeded "pick up as hung" hint on wall items lying on furniture
- Fixed key conflicts with Alt + LMB/F placement
- Fixed controls hint lines repeating up the screen while placing an item on some surfaces
- Fixed an unneeded Alt + LMB/F place hint on modded furniture
- Fixed items not being placed properly on the sides of barrels

## [2.0.0] - 2026-12-11

### Added

- **Extended small items rotation:** turn, push or pull a small item to switch it to the extended state, where it gets full freedom of movement, like big items (can be turned off with the new "Extended small items rotation" option, *needs "Mouse rotation control" enabled*)
  - A small item goes back into your hand after a few seconds without rotation; "Keep extended state" turns off this automatic return
- **Reworked item placement on furniture:** a more precise way to place items on tables, shelves and other furniture, with extended rotation ("Neat item placement")
  - The ability to change the distance for placement mode activation ("Placement reach")
  - An item resets its orientation a few seconds after you look away from the furniture surface; "Keep placement rotation" turns off this automatic reset
  - The ability to place an item with Alt + LMB/F on furniture that would otherwise use it, such as a cup on a water barrel instead of filling it
- **Compass course alignment:** right-click a compass lying on deck to turn it to the boat's course, or right-click a compass you hold to keep it on the boat's course ("Compass course alignment")
- **Easy wall hanging:** the item in your hand moves to the lower right of your view so it no longer covers the spot, and items hang exactly at the point where you look ("Easy wall hanging")
  - The ability to change the distance for wall attachment mode activation ("Wall attachment reach")
- **Improved wall attachment system:** while you aim an item at a wall, you can turn it on every axis and set its depth to hang it just the way you want
  - Hold the modifier key and the axis swap key to tilt it at any angle ("Wall attachment tilt" *needs "Easy wall hanging" enabled*)
  - Scroll with the modifier key to hang it deeper in or farther out ("Wall attachment depth")
  - The ability to invert the left/right turn with the new "Invert hanging turn" option
- **New Alt + LMB/F key combination:** hold the modifier key while picking up an item to keep its pose
  - The ability to pick up small items like big ones: right where they lie, keeping their rotation
  - The ability to keep the depth and rotation of a hung item, to hang it back the same way or make a correction; items hung in the current session don't need the modifier key held
- **New MMB hotkey to reset the item state:** the new "Reset orientation key" lets you reset the orientation of the held item, including while placing it on furniture or hanging it on a wall; a small item returns to its vanilla state in your hand
  - Option "Reset orientation with modifier key" to make the reset key work only while you hold the modifier key
- **Wall attachment top arrow:** while you aim an item at a wall, an arrow beside the preview shows which way its top faces ("Wall attachment top arrow")
- Compasses, including the sun compass, can be pulled right up to your face, so it is easier to determine local noon
- Controls hints for the mod's features
- Protection against errors: a feature that keeps running into errors for several seconds turns off until you restart the game, so the rest of the mod and the game keep working
- API for other mods: their authors can adapt Deft Hands to their items, see [API.md](https://github.com/KeeviDev/SailwindDeftHands/blob/master/API.md)
- "Item Rotation Configuration" config section:
  - Keep turning level — big items turn around the vertical, or the deck's vertical on a boat, so they stay level
  - Keep rolling level — big items roll around a level axis, even when you look up or down
  - Keep tilting level — on a boat, big items tilt around an axis level with the deck
  - Lock tilt — up/down mouse movement doesn't tilt big items while you hold only the modifier key or also the axis swap key
- "Held Item Configuration" config section:
  - Horizontal stabilization — big items you carry keep facing the same way when you look up or down, in the world or on the deck of your boat
  - Heading stabilization — big items you carry keep facing the same way when you turn around, in the world or on the deck of your boat

### Changed

- **Reworked item holding system:** by default only horizontal stabilization is on, which keeps the held item facing the same way when you look up or down, in the world or relative to the deck on a boat ("Horizontal stabilization"); keeping its facing when you turn around stays off by default ("Heading stabilization")
- **New axis orientation for more predictable item rotation:** items now turn, roll and tilt around level axes, following the deck on a boat, instead of depending on your view; turn off the new "Keep turning level", "Keep rolling level" and "Keep tilting level" options for the old behaviour
- Items you take out of the cart are now in the reset state, relative to the horizon or your boat's deck instead of your view
- Configuration file is reorganized: the main options now sit in the "Held Item Features", "Small Item Features" and "Wall Attachment Features" sections, and their settings in the matching "Configuration" sections; options that moved start from their defaults, so if you changed them, set them again
- The 180° turn limit of HooksHangMore hooks is lifted when the new wall item rotation is enabled
- Items that already hung when you loaded the game now keep their hanging offset only when you pick them up with the modifier key held
- "Mouse rotation control" now affects only items in your hand: items you hang on walls turn with their own options
- "Legacy rotation control" turned off now blocks the game's own rotation only where mouse rotation is enabled and available, so with "Mouse rotation control" off the game's rotation stays under your control
- "Push/pull on scroll wheel" is now "Push/pull control" with "Off", "Scroll" and "Scroll With Modifier Key Only" options; "Scroll" also needs the modifier key while mouse rotation is off and legacy rotation is on, so plain scroll is available for vanilla rotation
- "Alternative rotation axis" is now called "Switch turn/roll axes" and affects only the held item, so hooks, maps and other small wall-attachable items roll with left/right mouse movement however it is set
- Turning the held item on the alternative axis now goes the other way by default
- Mouse rotation now starts a moment after you press the modifier key, so the item no longer turns the wrong way when you press the axis swap key just after it
- The quadrant no longer snaps to zero near level; while it is tilted in your hand, the controls hint shows the key that levels it
- "Rotation activation key" is now called "Rotation modifier key"; if you changed it, set it again

### Fixed

- Holding the modifier key with a compass, spyglass, fishing rod or another item that uses the scroll wheel no longer freezes the camera
- Mouse rotation and push/pull no longer stop working on an item that another mod keeps in your hand when you try to drop it, such as a braced Tent and Plank pole

## [1.2.1] - 2026-10-04

### Fixed

- Big items pushed with the scroll wheel are no longer held back by the game's easy cargo placement in tight spots; scrolling hard now overpowers it, while gentle scrolling still lets it push the item away
- Big items pushed against a wall no longer get dragged into or through it when you look around

## [1.2.0] - 2026-09-30

### Added

- Wall attachment rotation: tilt hooks, maps, shelves and other wall-attachable items with the mouse to hang them at any angle on walls, ceilings and floors
  - Can be turned off with the new "Wall attachment rotation" config option

### Fixed

- Items attached to ceilings and floors are no longer turned to a fixed or skewed direction; they now face the way they look in your hand (vanilla bug)

## [1.1.0] - 2026-09-26

### Added

- "Axis Inversion" config section:
  - Invert vertical — reverses which way up/down mouse movement tilts the held item
  - Invert roll — reverses which way left/right mouse movement rolls items
  - Invert turn — reverses which way left/right mouse movement turns items around the vertical axis

### Changed

- Turning on the alternative axis now goes the other way by default

## [1.0.0] - 2026-09-25

### Initial release

- Mouse rotation control
- Push/pull on scroll wheel
- Ability to disable legacy rotation control
- Weight simulation with presets

[2.1.0]: https://github.com/KeeviDev/SailwindDeftHands/releases/tag/v2.1.0
[2.0.0]: https://github.com/KeeviDev/SailwindDeftHands/releases/tag/v2.0.0
[1.2.1]: https://github.com/KeeviDev/SailwindDeftHands/releases/tag/v1.2.1
[1.2.0]: https://github.com/KeeviDev/SailwindDeftHands/releases/tag/v1.2.0
[1.1.0]: https://github.com/KeeviDev/SailwindDeftHands/releases/tag/v1.1.0
[1.0.0]: https://github.com/KeeviDev/SailwindDeftHands/releases/tag/v1.0.0
