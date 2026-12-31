using DeftHands.Api;
using DeftHands.Configuration;
using DeftHands.Utils;
using HarmonyLib;
using System;
using UnityEngine;
using Outline = cakeslice.Outline;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Places the held small item on the table or other surface for items it is aimed at while Neat Item Placement is
    /// on and runs, in a pose the player can turn, and puts it down in that pose. Keeps the item clear of what it would
    /// reach into, or outlines it red and keeps it in the hand when it can't be cleared.
    /// </summary>
    [DefaultExecutionOrder(10000)]
    public class FurniturePlacement : MonoBehaviour
    {
        /// <summary>
        /// Seconds after looking away from a surface during which the item's rotation on it is kept, while Keep
        /// Placement Rotation is off.
        /// </summary>
        public const float MemoryTime = 2f;

        /// <summary>
        /// Largest angle, in degrees, between a surface and the level at which an item that stands upright rests along
        /// the surface rather than level.
        /// </summary>
        private const float MaxSurfaceTilt = 20f;

        /// <summary>Smallest angle, in degrees, from its resting rotation at which the item counts as turned.</summary>
        private const float MinTurnAngle = 0.5f;

        /// <summary>Size of the box that stands for the surface, in metres.</summary>
        private const float GroundSize = 20f;

        /// <summary>Depth below the scene at which the colliders used for measuring are kept, in metres.</summary>
        private const float MeasuringDepth = 10000f;

        private const int IgnoreRaycastLayer = 2;

        private const int RedOutlineColor = 2;

        private static readonly AccessTools.FieldRef<GoPointerButton, Outline> ItemOutline =
            ReflectionUtils.FindFieldRef<GoPointerButton, Outline>("outline");

        private static FurniturePlacement instance;

        private ShipItem currentItem;

        private ItemShape currentShape;

        /// <summary>The parent of the colliders used for measuring, kept below the scene.</summary>
        private Transform measuringRoot;

        /// <summary>
        /// A box whose top face lies at its transform's origin, standing for the surface the item is put on.
        /// </summary>
        private BoxCollider ground;

        private bool isPlacing;

        /// <summary>Whether <see cref="PlaceHeldItem"/> posed the item on a surface this frame.</summary>
        private bool isPosed;

        /// <summary>The item's rotation relative to <see cref="surfaceFrame"/>.</summary>
        private Quaternion rotationOnSurface = Quaternion.identity;

        /// <summary>
        /// Whether <see cref="rotationOnSurface"/> is kept for the next surface the item is aimed at.
        /// </summary>
        private bool remembersRotation;

        /// <summary>
        /// The rotation remembered for the held item, where each surface starts it as a small item.
        /// </summary>
        private readonly SurfaceRotationMemory surfaceRotation = new SurfaceRotationMemory();

        /// <summary>
        /// Holds the rotation, in the visible world, the held item starts at on the surface it is placed on this frame,
        /// if any.
        /// </summary>
        private Quaternion? startingRotation;

        /// <summary>Whether the player turned or reset the item on the surface it is placed on.</summary>
        private bool isRotationChanged;

        private float leftSurfaceTime;

        /// <summary>The rotation whose up is the surface's and whose forward is the player's heading on it.</summary>
        private Quaternion surfaceFrame = Quaternion.identity;

        /// <summary>The item's pose on the surface in the visible world.</summary>
        private Pose shownPose;

        /// <summary>The item's pose on the surface in the space its physics twin moves in.</summary>
        private Pose bodyPose;

        private bool overlaps;

        /// <summary>The item let go on a surface this frame, to be put down in <see cref="placedPose"/>.</summary>
        private ShipItem placedItem;

        private Pose placedPose;

        /// <summary>Gets the up direction of the surface the held item is placed on, in the visible world.</summary>
        public Vector3 SurfaceUp => surfaceFrame * Vector3.up;

        /// <summary>
        /// Returns the axis level with the surface the held item is placed on that runs across the view of
        /// <paramref name="view"/>, in the visible world.
        /// </summary>
        public Vector3 GetTiltAxis(Transform view)
        {
            return Vector3.ProjectOnPlane(view.right, SurfaceUp).normalized;
        }

        /// <summary>Gets whether the item placed on a surface is turned away from its resting rotation.</summary>
        public bool IsTurned =>
            currentShape != null && Quaternion.Angle(rotationOnSurface, currentShape.RestingRotation) > MinTurnAngle;

        public static FurniturePlacement GetInstance()
        {
            if (instance == null)
                instance = PersistentObject.Create<FurniturePlacement>();

            return instance;
        }

        /// <summary>
        /// Stops the placement's updates and ends placing the held item on a surface, so that its holder poses it
        /// again.
        /// </summary>
        public static void Disable()
        {
            if (instance == null)
                return;

            instance.enabled = false;
            instance.isPosed = false;
            instance.placedItem = null;
            instance.overlaps = false;
            if (instance.isPlacing)
            {
                instance.isPlacing = false;
                QuadrantInspection.Restore(instance.currentItem);
            }
        }

        /// <summary>Forgets the rotations items had on surfaces for items.</summary>
        public static void ForgetSurfaceRotations()
        {
            if (instance != null)
                instance.surfaceRotation.ForgetAll();
        }

        /// <summary>
        /// Returns whether the held <paramref name="item"/> is placed on the table or other surface for items it is
        /// aimed at this frame.
        /// </summary>
        public static bool IsPlacing(PickupableItem item)
        {
            return instance != null && instance.CanPlace(item);
        }

        /// <summary>
        /// Returns whether a click with the rotation modifier key held puts the held <paramref name="item"/> down on the
        /// table or other surface for items it is aimed at, in place of what that surface itself does with the item: it
        /// <see cref="IsPlacing"/>, a rotation modifier key is set, and the item's rules don't say it uses the keys.
        /// </summary>
        public static bool PlacesOnModifierClick(PickupableItem item)
        {
            return ModInput.HasRotationModifier
                && !ItemRuleBook.Says(item, rules => rules.UsesKeys)
                && IsPlacing(item);
        }

        /// <summary>
        /// Gets whether the held item is placed on the table or other surface for items it is aimed at this frame.
        /// </summary>
        public static bool IsPlacingHeldItem => instance != null && instance.CanPlace(instance.currentItem);

        /// <summary>
        /// Returns whether the game itself shows the held <paramref name="item"/> at the table or other surface for
        /// items its holder points at: the item is held as a small item and not <see cref="IsPlacing"/>.
        /// </summary>
        public static bool IsShownByGame(PickupableItem item)
        {
            return item is ShipItem shipItem
                && SurfaceAim.IsPointedAtSurfaceForItems(shipItem)
                && !ExtendedHold.IsHeldLikeBig(item)
                && !IsPlacing(item);
        }

        /// <summary>
        /// Returns whether <paramref name="item"/>, held by no one, lies on a table or other surface for items it can be
        /// put down on (<see cref="PickupSurface.LiesOnSurfaceForItems"/>).
        /// </summary>
        public bool LiesOnSurfaceForItems(ShipItem item)
        {
            ItemShape shape = SurfaceAim.CanBePutOnSurfacesForItems(item)
                ? ItemShape.Measure(item, measuringRoot)
                : null;
            if (shape == null)
                return false;

            bool liesOnSurface = PickupSurface.LiesOnSurfaceForItems(item, shape, out _);
            shape.Discard();
            return liesOnSurface;
        }

        /// <summary>
        /// Registers the currently held item and forgets the previous one's rotation on a surface. The surfaces the
        /// new item is aimed at as a small item start it at the rotation <see cref="SurfaceRotationMemory"/>
        /// remembers for it.
        /// </summary>
        /// <param name="item">The item now held, or null if nothing is held.</param>
        /// <param name="wasHung">Whether the item was taken off a surface it was hung on since the save loaded.</param>
        public void SetCurrentItem(PickupableItem item, bool wasHung)
        {
            if (currentShape != null)
                currentShape.Discard();

            currentItem = item as ShipItem;
            currentShape = null;
            MeasureCurrentItem();
            isPlacing = false;
            remembersRotation = false;
            startingRotation = null;
            overlaps = false;
            placedItem = null;
            surfaceRotation.OnPickup(currentItem, currentShape, wasHung);
        }

        /// <summary>
        /// Makes the held item start at <paramref name="rotation"/>, given in the visible world, when it starts being
        /// placed on a surface this frame.
        /// </summary>
        public void StartPlacingAt(Quaternion rotation)
        {
            startingRotation = rotation;
        }

        /// <summary>
        /// Turns the item placed on a surface by <paramref name="rotation"/>, given in the visible world, as a turn by
        /// the player (<see cref="NoteTurnByPlayer"/>).
        /// </summary>
        public void Turn(Quaternion rotation)
        {
            rotationOnSurface = Quaternion.Inverse(surfaceFrame) * rotation * surfaceFrame * rotationOnSurface;
            NoteTurnByPlayer();
        }

        /// <summary>
        /// Gets the rotation of the item placed on a surface, relative to the surface's frame, which faces the way the
        /// player looks.
        /// </summary>
        public Quaternion RotationOnSurface => rotationOnSurface;

        /// <summary>
        /// Gives the item placed on a surface <paramref name="rotation"/>, relative to the surface's frame, as a turn
        /// by the player (<see cref="NoteTurnByPlayer"/>).
        /// </summary>
        public void SetRotationOnSurface(Quaternion rotation)
        {
            rotationOnSurface = Quaternion.Normalize(rotation);
            NoteTurnByPlayer();
        }

        /// <summary>
        /// Turns the item placed on a surface <paramref name="share"/> of the way from <paramref name="from"/>, a
        /// rotation relative to the surface's frame, to its resting rotation there, as a turn by the player
        /// (<see cref="NoteTurnByPlayer"/>).
        /// </summary>
        /// <param name="share">0 for <paramref name="from"/>, 1 for the resting rotation.</param>
        public void TurnTowardRest(Quaternion from, float share)
        {
            if (currentShape == null)
                return;

            rotationOnSurface = Quaternion.Slerp(from, currentShape.RestingRotation, share);
            NoteTurnByPlayer();
        }

        /// <summary>
        /// Marks the item placed on a surface as turned by the player, forgets the rotation remembered for it,
        /// and restarts the time after which an item held like a big item goes back into the hand.
        /// </summary>
        private void NoteTurnByPlayer()
        {
            isRotationChanged = true;
            surfaceRotation.Forget();
            ExtendedHold.GetInstance().NoteActivity(currentItem);
        }

        /// <summary>
        /// Forgets the held item's rotation on the last surface, and the rotation remembered for it unless a
        /// rotation in the hand leaves that remembered, so that it starts from its rotation in the hand on the next
        /// one.
        /// </summary>
        public void ForgetRotation()
        {
            remembersRotation = false;
            surfaceRotation.ForgetUnlessKeptInHand();
        }

        /// <summary>
        /// Returns whether the held <paramref name="item"/>, just taken by the surface for items it was clicked on, is
        /// let go: false while it is placed on that surface, would stay where it is let go and can't be cleared of what
        /// it reaches into. When it is let go and stays there, remembers the pose to put it down in. Must be called
        /// before the item is let go.
        /// </summary>
        public bool TryPlace(PickupableItem item)
        {
            placedItem = null;
            if (!CanPlace(item) || !StaysWhereLetGo(currentItem) || !TryUpdatePose())
                return true;

            if (overlaps)
                return false;

            QuadrantInspection.StopTurning(currentItem);
            placedItem = currentItem;
            placedPose = bodyPose;
            return true;
        }

        /// <summary>
        /// Puts the item <see cref="TryPlace"/> let go down in the pose it was shown in, at rest. Must be called once
        /// the item is let go.
        /// </summary>
        public void PutDownPlacedItem()
        {
            ShipItem item = placedItem;
            placedItem = null;
            if (item == null || item.held != null)
                return;

            ItemRigidbody body = item.GetItemRigidbody();
            if (body == null)
                return;

            item.transform.SetPositionAndRotation(
                AttachmentSpace.ToVisibleWorld(item, placedPose.position),
                AttachmentSpace.ToVisibleWorld(item, placedPose.rotation));
            body.transform.SetPositionAndRotation(placedPose.position, placedPose.rotation);
            WallAttachmentRoll.NoteFinalPose(item);
            surfaceRotation.NotePlaced(item, item == currentItem ? currentShape : null, surfaceFrame);
            DeftHandsApi.RaisePlaced(item);

            Rigidbody rigidbody = body.GetBody();
            if (rigidbody == null)
                return;

            rigidbody.position = placedPose.position;
            rigidbody.rotation = placedPose.rotation;
            if (!rigidbody.isKinematic)
            {
                rigidbody.velocity = Vector3.zero;
                rigidbody.angularVelocity = Vector3.zero;
            }
        }

        private void Awake()
        {
            var measuringObject = new GameObject("DeftHands_PlacementMeasuring");
            measuringObject.layer = IgnoreRaycastLayer;
            measuringRoot = measuringObject.transform;
            measuringRoot.SetParent(transform, false);
            measuringRoot.position = Vector3.down * MeasuringDepth;

            var groundObject = new GameObject("DeftHands_PlacementGround");
            groundObject.layer = IgnoreRaycastLayer;
            groundObject.transform.SetParent(measuringRoot, false);
            ground = groundObject.AddComponent<BoxCollider>();
            ground.isTrigger = true;
            ground.size = Vector3.one * GroundSize;
            ground.center = Vector3.down * (GroundSize / 2f);
        }

        /// <summary>
        /// Poses the held item on the surface for items it is aimed at, or stops placing it when it is aimed at none.
        /// Must be called right after the holder places the held item for the frame.
        /// </summary>
        public void PlaceHeldItem()
        {
            if (currentShape == null && SurfaceAim.IsAimedAtSurfaceForItems(currentItem))
                MeasureCurrentItem();

            isPosed = CanPlace(currentItem) && TryUpdatePose();
            if (!isPosed)
            {
                LeaveSurface();
                return;
            }

            currentItem.transform.SetPositionAndRotation(shownPose.position, shownPose.rotation);
        }

        private void LateUpdate()
        {
            try
            {
                ShowPose();
            }
            catch (Exception error)
            {
                FeatureGuard.ReportError(ModConfig.NeatItemPlacement, error);
            }
        }

        /// <summary>
        /// Puts the item posed on a surface this frame back in its pose there, after its own code moved it, and
        /// outlines it red while it overlaps what it would reach into.
        /// </summary>
        private void ShowPose()
        {
            if (!isPosed || currentItem == null)
                return;

            isPosed = false;
            currentItem.transform.SetPositionAndRotation(shownPose.position, shownPose.rotation);
            QuadrantInspection.ShowStraight(currentItem);
            if (overlaps)
                ShowRedOutline();
        }

        private bool CanPlace(PickupableItem item)
        {
            return FeatureGuard.IsOn(ModConfig.NeatItemPlacement)
                && item != null
                && PlacesOnSurfaceAimedAt(currentItem)
                && item == currentItem
                && currentShape != null
                && !HeldItemVisibility.IsHidden(currentItem)
                && SurfaceAim.IsAimedAtSurfaceForItems(currentItem)
                && SurfaceAim.HasHit;
        }

        /// <summary>
        /// Works out the pose the current item rests in on the surface looked at, against the real shape of an item
        /// looked at (<see cref="SurfaceItemShape"/>), moved out of what it would reach into when it would stay where it
        /// is let go, and returns whether it can rest there.
        /// </summary>
        private bool TryUpdatePose()
        {
            if (!SurfaceAim.TryGetHit(out Vector3 point, out Vector3 normal))
                return false;

            SurfaceItemShape.TryAimAtTwin(currentItem, ref point, ref normal);

            bool liesOnAnyFace = currentShape.IsFlat && !ExtendedHold.IsHeldLikeBig(currentItem);
            bool restsOnFace = RestsOnFace(currentItem, liesOnAnyFace, normal);
            Vector3 up = restsOnFace ? normal : AttachmentSpace.UpInWorld(currentItem);
            Quaternion frame = GetFacingFrame(currentItem.held.transform, up);
            if (!isPlacing)
                EnterSurface(frame);

            surfaceFrame = frame;
            bool restsAtCourse = CompassAlignment.TryGetLockedCourse(currentItem, up, out Quaternion course);
            Quaternion rotation = restsAtCourse ? course : frame * rotationOnSurface;
            if (!currentShape.TryRestAgainst(ground, point, normal, rotation, out Vector3 position))
                return false;

            bodyPose = new Pose(
                AttachmentSpace.ToAttachmentSpace(currentItem, position),
                AttachmentSpace.ToAttachmentSpace(currentItem, rotation));
            Quaternion toSurfaceUp = Quaternion.FromToRotation(Vector3.up, up);
            Vector3 bodyUp = AttachmentSpace.ToAttachmentSpace(currentItem, toSurfaceUp) * Vector3.up;
            if (!restsOnFace)
                bodyPose = currentShape.DropOntoSupport(bodyPose, bodyUp);

            overlaps = StaysWhereLetGo(currentItem) && !currentShape.TrySettle(ref bodyPose, bodyUp);
            shownPose = new Pose(AttachmentSpace.ToVisibleWorld(currentItem, bodyPose.position), rotation);
            return ItemShape.IsUsable(bodyPose.position) && ItemShape.IsUsable(shownPose.position);
        }

        /// <summary>
        /// Starts placing the current item on a surface framed by <paramref name="frame"/>: at the rotation given to
        /// <see cref="StartPlacingAt"/> this frame, forgetting the rotation remembered for it; else, while it is held
        /// as a small item, at the rotation <see cref="SurfaceRotationMemory"/> remembers for it; else at its
        /// rotation on the last surface while that is remembered (<see cref="RemembersRotationOnLastSurface"/>); or
        /// else at <see cref="GetStartingRotation"/>. A compass locked to the course rests at the course whatever
        /// rotation it starts at.
        /// </summary>
        private void EnterSurface(Quaternion frame)
        {
            if (startingRotation.HasValue)
            {
                rotationOnSurface = Quaternion.Inverse(frame) * startingRotation.Value;
                startingRotation = null;
                surfaceRotation.Forget();
            }
            else if (!ExtendedHold.IsHeldLikeBig(currentItem)
                && surfaceRotation.TryGet(currentItem, out Quaternion rememberedRotation))
                rotationOnSurface = rememberedRotation;
            else if (!RemembersRotationOnLastSurface())
                rotationOnSurface = GetStartingRotation(frame);

            isRotationChanged = false;
            isPlacing = true;
        }

        /// <summary>
        /// Returns whether the item's rotation on the last surface is remembered: its rules allow rotation memory, it
        /// left that surface in the usual hold, and within <see cref="MemoryTime"/> seconds or while Keep Placement
        /// Rotation is on.
        /// </summary>
        private bool RemembersRotationOnLastSurface()
        {
            return remembersRotation
                && ItemRuleBook.Allows(currentItem, rules => rules.RotationMemory)
                && (ModConfig.KeepPlacementRotation.Value || Time.time - leftSurfaceTime <= MemoryTime);
        }

        /// <summary>
        /// Returns whether Neat Item Placement places the held <paramref name="item"/> on what its holder points at, as
        /// the rules of the item and of the item it points at allow.
        /// </summary>
        public static bool PlacesOnSurfaceAimedAt(ShipItem item)
        {
            if (item == null || !ItemRuleBook.Allows(item, rules => rules.NeatPlacement))
                return false;

            PickupableItem surfaceItem = item.held != null && GoPointerFields.PointedAtButton != null
                ? GoPointerFields.PointedAtButton(item.held) as PickupableItem
                : null;
            return surfaceItem == null || ItemRuleBook.Allows(surfaceItem, rules => rules.NeatPlacementOnIt);
        }

        /// <summary>
        /// Stops placing the current item. An item held like a big item gets the rotation the player gave it on the
        /// surface in the hand; any other is remembered with its rotation on the surface, the one the player gave it
        /// whether or not it rested at the course, and while Keep Placement Rotation is on that rotation becomes the
        /// rotation the item keeps when let go (<see cref="SurfaceRotationMemory.NoteLeftSurface"/>).
        /// </summary>
        private void LeaveSurface()
        {
            overlaps = false;
            startingRotation = null;
            if (!isPlacing)
                return;

            QuadrantInspection.Restore(currentItem);
            isPlacing = false;
            if (ExtendedHold.IsHeldLikeBig(currentItem))
            {
                if (isRotationChanged && currentItem.held != null)
                    TurnInHand();
                return;
            }

            remembersRotation = true;
            leftSurfaceTime = Time.time;
            surfaceRotation.NoteLeftSurface(currentItem, currentShape, rotationOnSurface);
        }

        /// <summary>
        /// Gives the current item, held like a big item, its rotation on the surface in the hand from this frame on,
        /// measured against the level and the player's heading.
        /// </summary>
        private void TurnInHand()
        {
            if (GoPointerFields.BigItemLocalRot == null)
                return;

            Transform holder = currentItem.held.transform;
            Quaternion handFrame = GetFacingFrame(holder, AttachmentSpace.UpInWorld(currentItem));
            Quaternion rotationInHand = Quaternion.Inverse(holder.rotation) * handFrame * rotationOnSurface;
            GoPointerFields.BigItemLocalRot(currentItem.held) = rotationInHand;
            currentItem.heldRotationOffset = 0f;
            currentItem.transform.rotation = holder.rotation * rotationInHand;
            ExtendedHold.RememberPlacedRotation(currentItem.held);
        }

        /// <summary>
        /// Returns the rotation, relative to <paramref name="frame"/>, the current item starts with on a surface: its
        /// rotation in the hand while held like a big item, its resting rotation otherwise.
        /// </summary>
        private Quaternion GetStartingRotation(Quaternion frame)
        {
            if (!ExtendedHold.IsHeldLikeBig(currentItem) || GoPointerFields.BigItemLocalRot == null)
                return currentShape.RestingRotation;

            GoPointer holder = currentItem.held;
            Quaternion rotationInHand = Quaternion.AngleAxis(currentItem.heldRotationOffset, Vector3.right)
                * GoPointerFields.BigItemLocalRot(holder);
            return Quaternion.Inverse(frame) * holder.transform.rotation * rotationInHand;
        }

        /// <summary>
        /// Returns whether <paramref name="item"/> rests on a face along a surface whose normal is
        /// <paramref name="normal"/>, rather than level: it <paramref name="liesOnAnyFace"/>, or the surface lies
        /// within <see cref="MaxSurfaceTilt"/> of the level of its deck or the horizon.
        /// </summary>
        public static bool RestsOnFace(ShipItem item, bool liesOnAnyFace, Vector3 normal)
        {
            return liesOnAnyFace || Vector3.Angle(normal, AttachmentSpace.UpInWorld(item)) <= MaxSurfaceTilt;
        }

        /// <summary>
        /// Returns the rotation whose up is <paramref name="up"/> and whose forward is the heading of
        /// <paramref name="holder"/> across the plane facing it.
        /// </summary>
        public static Quaternion GetFacingFrame(Transform holder, Vector3 up)
        {
            Vector3 right = Vector3.ProjectOnPlane(holder.right, up);
            return right.sqrMagnitude < VectorUtils.MinDirectionSqrMagnitude
                ? Quaternion.FromToRotation(Vector3.up, up)
                : Quaternion.LookRotation(Vector3.Cross(right.normalized, up), up);
        }

        /// <summary>
        /// Returns whether <paramref name="item"/> stays where it is let go: it is bought, and not attached, stowed or
        /// put in a stove.
        /// </summary>
        private static bool StaysWhereLetGo(ShipItem item)
        {
            ItemRigidbody body = item.GetItemRigidbody();
            return item.sold && body != null && !body.attached && !body.disableCol && !body.inStove;
        }

        /// <summary>Measures the shape of the current item when it can be put down on surfaces for items.</summary>
        private void MeasureCurrentItem()
        {
            if (currentItem == null || !SurfaceAim.CanBePutOnSurfacesForItems(currentItem))
                return;

            currentShape = ItemShape.Measure(currentItem, measuringRoot);
        }

        private void ShowRedOutline()
        {
            Outline outline = ItemOutline != null ? ItemOutline(currentItem) : null;
            if (outline == null)
                return;

            outline.color = RedOutlineColor;
            outline.enabled = true;
        }
    }
}
