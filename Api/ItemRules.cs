using System;
using UnityEngine;

namespace DeftHands.Api
{
    /// <summary>
    /// Describes how Deft Hands treats the items a set of rules applies to. Every rule is a function of the item that
    /// Deft Hands asks whenever it needs the answer, so a rule can follow a mode of the item; a rule left null keeps
    /// Deft Hands' usual behaviour. A feature turned off for an item behaves as if Deft Hands were not installed for
    /// that feature, so the game's own controls come back. Rules about the mouse, the scroll wheel and the keys also
    /// hold for the controller's right stick and the buttons that replace them.
    /// </summary>
    public sealed class ItemRules
    {
        /// <summary>Makes Deft Hands leave the item alone entirely while it returns true.</summary>
        public Func<PickupableItem, bool> IsPaused;

        /// <summary>
        /// Makes Deft Hands' keys do nothing for the held item and hides their hints while it returns true: rotating,
        /// pushing and pulling, setting the depth, the reset key and the right mouse button actions.
        /// </summary>
        public Func<PickupableItem, bool> UsesKeys;

        /// <summary>
        /// Leaves the item's tilt and rotation in the hand to the item while it returns true: Deft Hands neither
        /// rotates, resets nor holds it like a big item.
        /// </summary>
        public Func<PickupableItem, bool> OwnsPose;

        /// <summary>Decides whether the mouse rotates the item in the hand while a rotation key is held.</summary>
        public Func<PickupableItem, bool> MouseRotation;

        /// <summary>
        /// Decides whether the item held like a big item keeps facing the same way when the player looks up or down or
        /// turns around ("Horizontal stabilization" and "Heading stabilization").
        /// </summary>
        public Func<PickupableItem, bool> Stabilization;

        /// <summary>Decides whether up/down mouse movement tilts the item.</summary>
        public Func<PickupableItem, bool> Tilt;

        /// <summary>Decides whether left/right mouse movement rolls the item, for items held like a big item.</summary>
        public Func<PickupableItem, bool> Roll;

        /// <summary>Decides whether left/right mouse movement turns the item, for items held like a big item.</summary>
        public Func<PickupableItem, bool> Turn;

        /// <summary>
        /// Gives the axis left/right mouse movement drives without the secondary rotation key, instead of the player's
        /// "Switch turn/roll axes" setting.
        /// </summary>
        public Func<PickupableItem, RotationAxis> SideAxis;

        /// <summary>Decides whether the secondary rotation key rotates the item on the secondary axis.</summary>
        public Func<PickupableItem, bool> AxisSwap;

        /// <summary>
        /// Decides whether the item turns, rolls and tilts around level axes that follow the deck on a boat, instead of
        /// the player's "Keep turning level", "Keep rolling level" and "Keep tilting level" settings.
        /// </summary>
        public Func<PickupableItem, bool> KeepsLevel;

        /// <summary>
        /// Takes how far the mouse or the controller's right stick turns the item this frame, in degrees left/right and
        /// up/down, with the player's sensitivity, axis snapping and inertia applied and before inversion, and returns
        /// true when it used it, so Deft Hands does not rotate the item this frame.
        /// </summary>
        public Func<PickupableItem, Vector2, bool> HandleRotation;

        /// <summary>Decides whether the scroll wheel pushes and pulls the item.</summary>
        public Func<PickupableItem, bool> PushPull;

        /// <summary>
        /// Leaves the scroll wheel to the item while it returns true: it neither pushes, pulls nor turns the item with
        /// it, and lets the item's own scroll use run.
        /// </summary>
        public Func<PickupableItem, bool> ScrollBelongsToItem;

        /// <summary>Gives the closest distance, in metres, the item is pulled to.</summary>
        public Func<PickupableItem, float> MinHoldDistance;

        /// <summary>Gives the farthest distance, in metres, the item is pushed to.</summary>
        public Func<PickupableItem, float> MaxHoldDistance;

        /// <summary>
        /// Decides whether the item can be pulled as close as a compass, stays held like a big item there and hides its
        /// controls hint while closer than its initial hold distance.
        /// </summary>
        public Func<PickupableItem, bool> CloseUp;

        /// <summary>
        /// Gives the distance, in metres, the item is held at when picked up, for items whose prefab gives another one.
        /// </summary>
        public Func<PickupableItem, float> InitialHoldDistance;

        /// <summary>
        /// Leaves the right mouse button to the item while it returns true: it neither locks a compass to the course
        /// nor sends an item held like a big item back into the hand with it.
        /// </summary>
        public Func<PickupableItem, bool> RightClickBelongsToItem;

        /// <summary>Decides whether the item can be held like a big item ("Extended small items rotation").</summary>
        public Func<PickupableItem, bool> ExtendedRotation;

        /// <summary>
        /// Gives the seconds without rotation after which the item held like a big item goes back into the hand, while
        /// the player's "Keep extended state" is off; <see cref="float.PositiveInfinity"/> keeps it there.
        /// </summary>
        public Func<PickupableItem, float> IdleReturnTime;

        /// <summary>Decides whether picking the item up with the modifier key held keeps its pose.</summary>
        public Func<PickupableItem, bool> PickupInPlace;

        /// <summary>
        /// Decides whether Deft Hands places the item on tables and other furniture ("Neat item placement").
        /// </summary>
        public Func<PickupableItem, bool> NeatPlacement;

        /// <summary>
        /// Decides whether Deft Hands places held items on this item when it is a surface for items; false leaves
        /// placing on it to the game and its mod.
        /// </summary>
        public Func<PickupableItem, bool> NeatPlacementOnIt;

        /// <summary>
        /// Decides whether the item keeps the rotation it was given on furniture for its next placement.
        /// </summary>
        public Func<PickupableItem, bool> RotationMemory;

        /// <summary>
        /// Decides whether the item lies on its side along any surface it is put on, as flat items do, instead of
        /// standing level. Deft Hands asks it when it measures the item: on pickup and on
        /// <see cref="DeftHandsApi.HandBack"/>.
        /// </summary>
        public Func<PickupableItem, bool> LiesFlat;

        /// <summary>
        /// Gives the rotation, relative to upright and facing away from the player, the item rests in on a surface,
        /// instead of upright or, when it <see cref="LiesFlat"/>, on its widest side. Deft Hands asks it when it
        /// measures the item: on pickup and on <see cref="DeftHandsApi.HandBack"/>.
        /// </summary>
        public Func<PickupableItem, Quaternion> RestingRotation;

        /// <summary>
        /// Decides whether the item aimed at a table or other furniture stays in the hand until a click or a turn with
        /// the mouse starts placing it there, as a fishing rod does.
        /// </summary>
        public Func<PickupableItem, bool> ClickToPlace;

        /// <summary>
        /// Decides whether the item is locked to the course or turned to it with the right mouse button.
        /// </summary>
        public Func<PickupableItem, bool> CourseAlignment;

        /// <summary>
        /// Decides whether the item hangs where the player looks and the held item moves aside while it is aimed at a
        /// wall ("Easy wall hanging"); false brings back the game's own aim along the item.
        /// </summary>
        public Func<PickupableItem, bool> EasyWallHanging;

        /// <summary>Decides whether the held item moves aside while it is aimed at a wall.</summary>
        public Func<PickupableItem, bool> DrawAside;

        /// <summary>Decides whether the item is rolled for hanging ("Wall attachment rotation").</summary>
        public Func<PickupableItem, bool> WallRoll;

        /// <summary>
        /// Decides whether rolling and tilting the item for hanging stops for a moment at upright and flat.
        /// </summary>
        public Func<PickupableItem, bool> DeadZones;

        /// <summary>Decides whether the item is tilted for hanging ("Wall attachment tilt").</summary>
        public Func<PickupableItem, bool> WallTilt;

        /// <summary>Decides whether the scroll wheel sets how deep the item hangs ("Wall attachment depth").</summary>
        public Func<PickupableItem, bool> WallDepth;

        /// <summary>Decides whether an arrow beside the preview shows which way the item's top faces.</summary>
        public Func<PickupableItem, bool> TopArrow;

        /// <summary>
        /// Gives the distance, in metres, beyond the held item within which a wall takes it, instead of the player's
        /// "Wall attachment reach".
        /// </summary>
        public Func<PickupableItem, float> WallReach;

        /// <summary>
        /// Gives the point and normal, in the visible world, where the item attaches instead of Deft Hands' aim along
        /// the line of sight, and returns false when the item attaches nowhere; Deft Hands keeps its rotation, tilt,
        /// depth and drawing aside.
        /// </summary>
        public AttachmentAim Aim;

        /// <summary>Decides whether the collider it gets counts as a surface the item can hang on.</summary>
        public Func<PickupableItem, Collider, bool> HangSurface;

        /// <summary>Decides whether the item taken off a surface keeps the rotation and depth it hung with.</summary>
        public Func<PickupableItem, bool> RestoreHungPose;

        /// <summary>Decides whether the item hanging since the game loaded gets the "pick up as hung" hint.</summary>
        public Func<PickupableItem, bool> HungPickupHint;

        /// <summary>Decides whether the reset key resets the item.</summary>
        public Func<PickupableItem, bool> Reset;

        /// <summary>
        /// Resets the item when the reset key is pressed and returns true when it did, so Deft Hands does not reset it.
        /// </summary>
        public Func<PickupableItem, bool> HandleReset;

        /// <summary>Gives the tilt, in degrees, a reset gives a small item in the usual hold.</summary>
        public Func<PickupableItem, float> RestTilt;

        /// <summary>
        /// Gives how heavy the item feels while rotated and reset, in place of the weight Deft Hands works out from its
        /// mass: from 0, no inertia, to 1, the heaviest items under the player's weight preset. A set of rules gives
        /// either this or <see cref="Mass"/>.
        /// </summary>
        public Func<PickupableItem, float> Heaviness;

        /// <summary>
        /// Gives the mass, in the units of <c>ShipItem.mass</c>, Deft Hands works out how heavy the item feels from,
        /// in place of the item's own with its contents. A set of rules gives either this or <see cref="Heaviness"/>.
        /// </summary>
        public Func<PickupableItem, float> Mass;

        /// <summary>
        /// Decides whether Deft Hands adds its lines, for the features the item's rules allow, to the item's controls
        /// hint.
        /// </summary>
        public Func<PickupableItem, bool> ControlsHints;

        /// <summary>
        /// Decides whether the hints of the item looked at up close with empty hands hide: all of them for an item that
        /// attaches to walls, only the controls for any other item.
        /// </summary>
        public Func<PickupableItem, bool> HidesCloseHints;

        /// <summary>Decides whether the item let go keeps the pose it was shown in.</summary>
        public Func<PickupableItem, bool> LetGoPose;

        /// <summary>Decides whether the item taken out of the cart starts in the reset state.</summary>
        public Func<PickupableItem, bool> CartReset;
    }

    /// <summary>
    /// Gives the point and normal, in the visible world, where <paramref name="item"/> attaches, and returns false when
    /// it attaches nowhere.
    /// </summary>
    public delegate bool AttachmentAim(ShipItem item, out Vector3 point, out Vector3 normal);

    /// <summary>Names a Deft Hands feature whose state <see cref="DeftHandsApi.IsFeatureOn"/> gives.</summary>
    public enum Feature
    {
        /// <summary>Rotating the item in the hand with the mouse.</summary>
        MouseRotation,

        /// <summary>
        /// Keeping the facing of an item held like a big item ("Horizontal/Heading stabilization"); it acts only while
        /// the item is held like a big item.
        /// </summary>
        Stabilization,

        /// <summary>Pushing and pulling the item with the scroll wheel.</summary>
        PushPull,

        /// <summary>Holding a small item like a big item ("Extended small items rotation").</summary>
        ExtendedRotation,

        /// <summary>Placing the item on tables and other furniture ("Neat item placement").</summary>
        NeatPlacement,

        /// <summary>Locking a compass to the course ("Compass course alignment").</summary>
        CourseAlignment,

        /// <summary>Hanging the item where the player looks ("Easy wall hanging").</summary>
        EasyWallHanging,

        /// <summary>Rolling the item for hanging ("Wall attachment rotation").</summary>
        WallRoll,

        /// <summary>Tilting the item for hanging ("Wall attachment tilt").</summary>
        WallTilt,

        /// <summary>Setting how deep the item hangs ("Wall attachment depth").</summary>
        WallDepth,

        /// <summary>Resetting the item with the reset key.</summary>
        Reset,

        /// <summary>Rotating the item in the hand with the controller's right stick ("Right stick rotation").</summary>
        StickRotation
    }

    /// <summary>Names an axis left/right mouse movement drives.</summary>
    public enum RotationAxis
    {
        Roll,
        Turn
    }
}
