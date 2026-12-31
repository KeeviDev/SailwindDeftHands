# Deft Hands API

With this API another mod can:

- turn Deft Hands features off for its items, all of them or only some, and only while the item is in some mode if it
  wants;
- read and change what Deft Hands does with the held item: its rotation, distance, hanging pose and state.

## Setup

Reference `DeftHands.dll` and keep `DeftHands.xml`, which comes with it, next to it: your IDE then shows the
description of every rule and call. Add Deft Hands as a soft dependency. Put every call to Deft Hands in one separate class,
and call that class only when Deft Hands is installed. Then your mod also works without Deft Hands.

```csharp
[BepInDependency("com.keevi.defthands", BepInDependency.DependencyFlags.SoftDependency)]
public class Plugin : BaseUnityPlugin
{
    private void Awake()
    {
        if (Chainloader.PluginInfos.ContainsKey("com.keevi.defthands"))
            DeftHandsSupport.Register();
    }
}

internal static class DeftHandsSupport
{
    internal static void Register()
    {
        DeftHandsApi.AddRules(item => item.GetComponent<WoodPole>() != null, new ItemRules
        {
            ScrollBelongsToItem = item => true,
            WallRoll = item => !WoodPole.IsBraced(item),
            LiesFlat = item => true,
            Mass = item => 40f,
        });
    }
}
```

`AddRules(match, rules)` applies `rules` to every item for which `match` returns true. `RemoveRules(rules)` removes
them again.

`DeftHandsApi.ApiVersion` gives the version of the installed API. It grows when rules and calls are added or changed.
If your mod uses something added in a later version, check the version first, for example
`if (DeftHandsApi.ApiVersion >= 2)`, and call it from a separate method, so your mod still works with an older Deft
Hands. Rules and calls added or changed after version 1 say so in their description.

## How rules work

- A rule is a function. Deft Hands gives it the item and uses the value it returns.
- Deft Hands calls a rule every time it needs the answer, usually every frame. So the answer can change at any moment,
  for example when your item enters a mode.
- A rule you don't set: Deft Hands works for the item as usual.
- A feature turned off for an item works as if Deft Hands were not installed, so the game's own controls work again.
- If two mods add rules for the same item: a feature is off if any of them turns it off; for a number, the rules added
  first win.
- Keep rules fast: read a field of your item. Don't search the scene or call `GetComponent` in a rule.
- `match` is called only once for each item, so don't put the item's changing state in it.
- If a rule throws an exception, Deft Hands writes it to the log once and works as usual for that rule.

## Controller

Rules about the mouse, the scroll wheel and the keys also work for what replaces them on a controller. By default it is:

| Mouse and keyboard | Controller, "Right stick rotation" on | Controller, "Right stick rotation" off |
|---|---|---|
| Mouse movement | Right stick | Nothing: the game's own rotation works |
| Modifier key | LT | The game's "rotate held item" button |
| Secondary rotation key | RT | Nothing |
| Scroll wheel for push/pull and hanging depth | LT + RT + right stick | Modifier button + right stick |
| Reset key | LT + X | Modifier button + X |

- LT and RT are also the scroll wheel of the game. With `ScrollBelongsToItem` they scroll the item, so the right stick
  can't rotate it.
- The game's `GameState.lookingWithController` tells whether the player used the controller last. Deft Hands keeps it up
  to date.

## Rules

`bool` rules turn something on or off. Return `false` to turn it off for the item, unless the text says otherwise.

### All features

| Rule | Type | What it does |
|---|---|---|
| `IsPaused` | bool | `true`: all Deft Hands features are off for the item. |
| `UsesKeys` | bool | `true`: Deft Hands ignores its keys for the held item and hides their hints. Use it while the player presses keys of your mod that Deft Hands also uses. |
| `OwnsPose` | bool | `true`: your mod sets the item's tilt and rotation in the hand. Deft Hands does not rotate it, does not reset it and does not switch it to the extended state. |

### Mouse rotation

| Rule | Type | What it does |
|---|---|---|
| `MouseRotation` | bool | The mouse rotates the item in the hand while the modifier key or the secondary rotation key is held. |
| `Tilt` | bool | Up/down mouse movement tilts the item. |
| `Roll` | bool | Left/right mouse movement rolls the item, for items held like big items. |
| `Turn` | bool | Left/right mouse movement turns the item, for items held like big items. |
| `SideAxis` | `RotationAxis` | `Roll` or `Turn`: what left/right mouse movement does. Replaces the player's "Switch turn/roll axes" setting for the item. |
| `AxisSwap` | bool | The secondary rotation key switches between rolling and turning. `false`: turns off the secondary axis, so the key does nothing. |
| `Stabilization` | bool | An item held like a big item keeps facing the same way when the player looks up or down or turns around, as the player's "Horizontal stabilization" and "Heading stabilization" settings say. `false`: it follows the player's view. |
| `KeepsLevel` | bool | `true`: the item rotates around level axes that follow the deck on a boat; `false`: around axes that follow the player's view. Replaces the player's "Keep turning/rolling/tilting level" settings for the item. |
| `HandleRotation` | (item, `Vector2`) → bool | Called every frame the player rotates the item with the mouse or the right stick, with the turn in degrees (x: left/right, y: up/down), sensitivity and inertia included. Return `true` if your mod used it; then Deft Hands does not rotate the item this frame. In API version 1 it was mouse movement, not degrees. |

`Tilt`, `Roll` and `Turn` don't limit the game's own rotation with the scroll wheel.

### Push and pull

| Rule | Type | What it does |
|---|---|---|
| `PushPull` | bool | The scroll wheel moves the item closer or farther. |
| `ScrollBelongsToItem` | bool | `true`: Deft Hands does not use the scroll wheel for the item at all, so your mod or the game can use it. |
| `MinHoldDistance` | float, metres | The closest the item can be pulled. |
| `MaxHoldDistance` | float, metres | The farthest the item can be pushed. |
| `CloseUp` | bool | `true`: the item can be pulled as close as a compass (0.2 m) and hides its controls hint there. Compasses have it by default. |
| `InitialHoldDistance` | float, metres | The distance the item is held at when picked up. Set it if your item is made from another item's prefab and is held at another distance. |

### Keys

| Rule | Type | What it does |
|---|---|---|
| `RightClickBelongsToItem` | bool | `true`: Deft Hands does nothing on the right mouse button for the item: it does not lock a compass and does not send the item back into the hand. |

### Extended small items rotation

| Rule | Type | What it does |
|---|---|---|
| `ExtendedRotation` | bool | The small item can switch to the extended state, where it is held like a big item. |
| `IdleReturnTime` | float, seconds | How long without rotation before the item goes back into the hand. `float.PositiveInfinity`: never. Not used while the player's "Keep extended state" is on: the item then stays in the extended state. |
| `PickupInPlace` | bool | Modifier key + pick up takes the item as it lies or hangs. |

### Neat item placement

| Rule | Type | What it does |
|---|---|---|
| `NeatPlacement` | bool | Deft Hands places the item on tables and other furniture. `false`: the game places it. |
| `NeatPlacementOnIt` | bool | Deft Hands places held items on this item, when this item is a surface for items. `false`: the game and your mod place items on it. |
| `RotationMemory` | bool | The item remembers the rotation it had on furniture for the next time. |
| `LiesFlat` | bool | `true`: the item lies on its side along any surface, like books and maps. `false`: it stands level, like most items. By default Deft Hands decides it from the item's proportions. Asked on pickup and on `HandBack`. |
| `RestingRotation` | `Quaternion` | The rotation the item rests in on a surface, relative to standing upright. Replaces upright, or lying on its widest side when it `LiesFlat`. Asked on pickup and on `HandBack`. |
| `ClickToPlace` | bool | `true`: the item stays in the hand at furniture until a click or a turn with the mouse starts placing it, like a fishing rod. Call `StopPlacing(item)` when the item's own use starts. |

### Compass course alignment

| Rule | Type | What it does |
|---|---|---|
| `CourseAlignment` | bool | The right mouse button locks the compass to the course, or turns a compass lying on deck to the course. |

### Hanging on walls

| Rule | Type | What it does |
|---|---|---|
| `EasyWallHanging` | bool | The item hangs where the player looks, moves aside in the hand, and turns on the wall. `false`: the game's own aim along the item. |
| `DrawAside` | bool | The item in the hand moves aside while it is aimed at a wall. `false`: it stays where it is, for example if your mod already holds it to the side. |
| `WallRoll` | bool | The item can be rolled for hanging. |
| `WallTilt` | bool | The item can be tilted for hanging. |
| `WallDepth` | bool | Modifier key + scroll sets how deep the item hangs. |
| `TopArrow` | bool | An arrow next to the preview shows where the item's top is. |
| `DeadZones` | bool | Rolling and tilting for hanging stop for a moment at upright and flat. |
| `WallReach` | float, metres | How far beyond the held item a wall can be to hang the item on it. Replaces the player's "Wall attachment reach" for the item. |
| `Aim` | `AttachmentAim` | `bool (ShipItem item, out Vector3 point, out Vector3 normal)`. Give the point and the surface normal, in world space, where the item hangs, or return `false` if it hangs nowhere. Deft Hands still rolls, tilts, sets the depth and moves the item aside. |
| `HangSurface` | (item, `Collider`) → bool | `false`: the item can't hang on this collider. |
| `RestoreHungPose` | bool | An item taken off a wall keeps the rotation and depth it hung with. |
| `HungPickupHint` | bool | The "pick up as hung" line in the controls hint of a hung item. |

### Reset key

| Rule | Type | What it does |
|---|---|---|
| `Reset` | bool | The reset key resets the item. |
| `HandleReset` | bool | Called when the player presses the reset key. Reset the item yourself and return `true`; then Deft Hands does not reset it. |
| `RestTilt` | float, degrees | The tilt a reset gives a small item in the usual hold. |

### Weight simulation

| Rule | Type | What it does |
|---|---|---|
| `Heaviness` | float, 0 to 1 | How heavy the item feels when rotated and reset. Replaces the weight Deft Hands takes from the item's mass. 0: no inertia. 1: like the heaviest items. The player's weight preset still applies. |
| `Mass` | float, `ShipItem.mass` units | The mass Deft Hands takes the weight from, instead of the item's own mass with its contents, as the game gives its rigidbody. For example, the sum of the crates on a pallet. |

Set either `Heaviness` or `Mass` in one rule set. `AddRules` throws an `ArgumentException` if both are set. It checks
this only when you add the rules: if you set the other one later, `Heaviness` wins.

### Controls hints

| Rule | Type | What it does |
|---|---|---|
| `ControlsHints` | bool | Deft Hands adds its lines to the item's controls hint. |
| `HidesCloseHints` | bool | The item's hints hide when the player looks at it up close with empty hands: all of them for an item that attaches to walls, only the controls for other items. `false`: they stay visible. Added in API version 2. |

### Other

| Rule | Type | What it does |
|---|---|---|
| `LetGoPose` | bool | A dropped or thrown item starts falling in the pose it was shown in. `false`: in the game's own pose. |
| `CartReset` | bool | A big item taken out of the cart starts upright. `false`: in the game's own pose. |

## Reading and changing state

| Call | What it does |
|---|---|
| `HeldItem` | The item the player holds, or null. |
| `IsRotating` | `true` while the player rotates the held item with the mouse or the controller's right stick, not with the game's own rotation. |
| `IsResetting` | `true` while the held item is still moving into the pose of a reset. |
| `LevelUp` | The up direction items are kept level to: the deck's on a boat, the world's otherwise. |
| `IsHeldLikeBig(item)` | `true` for a big item, held or not, and for the held small item in the extended state. |
| `IsPlacing(item)` | `true` while the held item is shown on the furniture it is aimed at. |
| `IsHanging(item)` | `true` while the held item is aimed at a wall, ceiling or floor to hang. |
| `HoldLikeBig(item)` | Switches the held small item to the extended state. Returns `true` if it is in it. |
| `ReturnToHand(item)` | Sends the small item in the extended state back into the hand. |
| `GetRotationInHand(item)` | The held item's rotation relative to the player's view. |
| `SetRotationInHand(item, rotation)` | Sets that rotation for an item held like a big item. Returns `false` and does nothing for other items. |
| `GetTilt(item)`, `SetTilt(item, degrees)` | The tilt of the held small item in the usual hold. `SetTilt` returns `false` and does nothing for an item not held or held like a big item. |
| `GetHoldDepth(item)`, `SetHoldDepth(item, metres)` | How far in front of the player the held item is. |
| `TryGetHangingRoll(item, out degrees)`, `SetHangingRoll(item, degrees)` | The roll the held small item will hang with. |
| `TryGetHangingPose(item, out rotation, out depth)`, `SetHangingPose(item, rotation, depth)` | The rotation, relative to the wall, and the depth the held item will hang with. |
| `StopPlacing(item)` | Stops placing the held item the player started placing with a click (`ClickToPlace`), so it stays in the hand until the next click. Returns `true` if it was being placed. |
| `TryGetPlacementRotation(item, out rotation)`, `SetPlacementRotation(item, rotation)` | The rotation of the held item shown on furniture, relative to the furniture surface facing the player. |
| `IsCourseLocked(item)`, `SetCourseLocked(item, locked)` | Whether the compass is locked to the course. |
| `IsFeatureOn(item, feature)` | `true` if the feature works for the item right now, with the player's settings and the rules of all mods. `feature` is one of `Feature.MouseRotation`, `Stabilization`, `PushPull`, `ExtendedRotation`, `NeatPlacement`, `CourseAlignment`, `EasyWallHanging`, `WallRoll`, `WallTilt`, `WallDepth`, `Reset`, `StickRotation` (added in API version 2). |
| `HandBack(item, keepHungPose)` | Makes Deft Hands start the held item over, as if it was just picked up: it measures the item again. Call it after your mod changes the held item's size, meshes or `wallAttachment`. |
| `KeyName(key)` | The short key name Deft Hands' hints use, for example "LAlt" or "RMB". |

## Events

| Event | When |
|---|---|
| `PickedUp` | The player picked up an item. |
| `LetGo` | The player let go of the held item. |
| `Rotated` | Each frame Deft Hands rotated the held item with the mouse or the controller's right stick. |
| `ResetStarted` | The reset key started resetting the held item. |
| `EnteredExtendedHold`, `LeftExtendedHold` | A small item switched to the extended state, or left it. |
| `Placed` | Deft Hands put the item down on furniture. |
| `Hung` | The item let go hangs on a wall, ceiling or floor. |

Call everything on Unity's main thread. If your event handler throws an exception, Deft Hands writes it to the log.
