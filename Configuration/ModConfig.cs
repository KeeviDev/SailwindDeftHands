using BepInEx.Configuration;
using DeftHands.Compat;
using UnityEngine;

namespace DeftHands.Configuration
{
    /// <summary>
    /// Holds Deft Hands' user-facing settings. <see cref="Bind"/> must run before any setting is read.
    /// </summary>
    internal static class ModConfig
    {
        private const string HeldItemFeaturesSection = "Held Item Features";
        private const string SmallItemFeaturesSection = "Small Item Features";
        private const string WallAttachmentFeaturesSection = "Wall Attachment Features";
        private const string HeldItemConfigurationSection = "Held Item Configuration";
        private const string SmallItemConfigurationSection = "Small Item Configuration";
        private const string WallAttachmentConfigurationSection = "Wall Attachment Configuration";
        private const string ItemRotationConfigurationSection = "Item Rotation Configuration";
        private const string KeysSection = "Keys";
        public const string ControllerSection = "Controller Settings";
        private const string AxisInversionSection = "Axis Inversion";
        private const string WeightSimulationSection = "Weight Simulation";

        public static ConfigEntry<bool> MouseRotationEnabled { get; private set; }
        public static ConfigEntry<PushPullMode> PushPullControl { get; private set; }
        public static ConfigEntry<bool> LegacyRotationEnabled { get; private set; }
        public static ConfigEntry<bool> ExtendedSmallItemsRotation { get; private set; }
        public static ConfigEntry<bool> KeepExtendedState { get; private set; }
        public static ConfigEntry<bool> NeatItemPlacement { get; private set; }
        public static ConfigEntry<float> PlacementReach { get; private set; }
        public static ConfigEntry<bool> KeepPlacementRotation { get; private set; }
        public static ConfigEntry<bool> CompassCourseAlignment { get; private set; }
        public static ConfigEntry<bool> EasyWallHanging { get; private set; }
        public static ConfigEntry<bool> WallAttachmentRotationEnabled { get; private set; }
        public static ConfigEntry<bool> WallAttachmentTilt { get; private set; }
        public static ConfigEntry<bool> WallAttachmentDepth { get; private set; }
        public static ConfigEntry<float> WallAttachmentReach { get; private set; }
        public static ConfigEntry<bool> WallAttachmentTopArrow { get; private set; }
        public static ConfigEntry<bool> HorizontalStabilization { get; private set; }
        public static ConfigEntry<bool> HeadingStabilization { get; private set; }
        public static ConfigEntry<float> RotationSensitivity { get; private set; }
        public static ConfigEntry<bool> SwitchTurnRollAxes { get; private set; }
        public static ConfigEntry<TiltLock> LockTilt { get; private set; }
        public static ConfigEntry<bool> KeepTurningLevel { get; private set; }
        public static ConfigEntry<bool> KeepRollingLevel { get; private set; }
        public static ConfigEntry<bool> KeepTiltingLevel { get; private set; }
        public static ConfigEntry<bool> KeepLegacyRotationLevel { get; private set; }
        public static ConfigEntry<KeyboardShortcut> RotationModifierKey { get; private set; }
        public static ConfigEntry<KeyboardShortcut> SecondaryRotationKey { get; private set; }
        public static ConfigEntry<bool> SecondaryRotationWithModifierKey { get; private set; }
        public static ConfigEntry<KeyboardShortcut> ResetOrientationKey { get; private set; }
        public static ConfigEntry<bool> ResetOrientationWithModifierKey { get; private set; }
        public static ConfigEntry<bool> RightStickRotation { get; private set; }
        public static ConfigEntry<float> ControllerRotationSensitivity { get; private set; }
        public static ConfigEntry<ControllerButton> ControllerModifierButton { get; private set; }
        public static ConfigEntry<ControllerButton> ControllerSecondaryButton { get; private set; }
        public static ConfigEntry<ControllerButton> ControllerResetButton { get; private set; }
        public static ConfigEntry<ControllerKind> ControllerType { get; private set; }
        public static ConfigEntry<bool> InvertVertical { get; private set; }
        public static ConfigEntry<bool> InvertRoll { get; private set; }
        public static ConfigEntry<bool> InvertTurn { get; private set; }
        public static ConfigEntry<bool> InvertHangingTurn { get; private set; }
        public static ConfigEntry<bool> RotationInertiaEnabled { get; private set; }
        public static ConfigEntry<RotationWeightPreset> WeightPreset { get; private set; }

        /// <summary>Gets whether Push/Pull Control is set to any use of the scroll wheel.</summary>
        public static bool PushPullEnabled => PushPullControl.Value != PushPullMode.Off;

        /// <summary>
        /// Binds every setting to <paramref name="config"/>, section by section in the order Configuration Manager
        /// shows the sections.
        /// </summary>
        public static void Bind(ConfigFile config)
        {
            BindHeldItemFeatures(config);
            BindSmallItemFeatures(config);
            BindWallAttachmentFeatures(config);
            BindHeldItemConfiguration(config);
            BindSmallItemConfiguration(config);
            BindWallAttachmentConfiguration(config);
            BindItemRotationConfiguration(config);
            BindKeys(config);
            BindController(config);
            BindAxisInversion(config);
            BindWeightSimulation(config);
        }

        private static void BindHeldItemFeatures(ConfigFile config)
        {
            MouseRotationEnabled = config.Bind(
                HeldItemFeaturesSection,
                "Mouse rotation control",
                true,
                new ConfigDescription(
                    "Hold the modifier key or the secondary rotation key and move the mouse to rotate the item in " +
                    "your hand."));

            PushPullControl = config.Bind(
                HeldItemFeaturesSection,
                "Push/pull control",
                PushPullMode.Scroll,
                new ConfigDescription(
                    "Scroll to move the held item closer or farther. \"Scroll\" uses plain scroll when that doesn't " +
                    "take rotation away from you, and otherwise may need the modifier key held; \"Scroll With " +
                    "Modifier Key Only\" always needs the modifier key."));

            LegacyRotationEnabled = config.Bind(
                HeldItemFeaturesSection,
                "Legacy rotation control",
                true,
                new ConfigDescription(
                    "This checkbox allows you to disable the game's original scroll-wheel rotation (scroll and " +
                    "Q + scroll) and NANDTweaks' third axis, to rotate items with the mouse-drag method only."));
        }

        private static void BindSmallItemFeatures(ConfigFile config)
        {
            ExtendedSmallItemsRotation = config.Bind(
                SmallItemFeaturesSection,
                "Extended small items rotation",
                true,
                new ConfigDescription(
                    "Turn a small item to the side, push or pull it to switch it to the extended state, where it " +
                    "gets full freedom of movement, like big items."));

            CompassCourseAlignment = config.Bind(
                SmallItemFeaturesSection,
                "Compass course alignment",
                true,
                new ConfigDescription(
                    "Right-click a compass you hold to keep it on the boat's course, or right-click a compass lying " +
                    "on deck to turn it to the boat's course."));

            NeatItemPlacement = config.Bind(
                SmallItemFeaturesSection,
                "Neat item placement",
                true,
                new ConfigDescription(
                    "Turns on a reworked, more precise way to place items on tables, shelves and other furniture, " +
                    "with extended rotation."));
        }

        private static void BindWallAttachmentFeatures(ConfigFile config)
        {
            EasyWallHanging = config.Bind(
                WallAttachmentFeaturesSection,
                "Easy wall hanging",
                true,
                new ConfigDescription(
                    "The item in your hand moves to the lower right of your view so it doesn't cover the spot, and " +
                    "items hang exactly at the point where you look."));

            WallAttachmentRotationEnabled = config.Bind(
                WallAttachmentFeaturesSection,
                "Wall attachment rotation",
                true,
                new ConfigDescription(
                    "Hold the modifier key and move the mouse left or right to roll the item you hang; it hangs on " +
                    "the wall, ceiling or floor at that angle."));

            WallAttachmentTilt = config.Bind(
                WallAttachmentFeaturesSection,
                "Wall attachment tilt",
                true,
                new ConfigDescription(
                    "Hold the secondary rotation key and move the mouse to tilt the item you hang at any angle to the " +
                    "wall, ceiling or floor. Needs \"Easy wall hanging\" turned on."));

            WallAttachmentDepth = config.Bind(
                WallAttachmentFeaturesSection,
                "Wall attachment depth",
                true,
                new ConfigDescription(
                    "Scroll with the modifier key to hang the item deeper in or farther out from the wall, ceiling " +
                    "or floor."));

            WallAttachmentTopArrow = config.Bind(
                WallAttachmentFeaturesSection,
                "Wall attachment top arrow",
                true,
                new ConfigDescription(
                    "While you aim an item at a wall, an arrow beside the preview shows which way its top faces."));
        }

        private static void BindHeldItemConfiguration(ConfigFile config)
        {
            HorizontalStabilization = config.Bind(
                HeldItemConfigurationSection,
                "Horizontal stabilization",
                true,
                new ConfigDescription(
                    "Items you carry keep facing the same way when you look up or down, in the world or on the deck " +
                    "of your boat."));

            HeadingStabilization = config.Bind(
                HeldItemConfigurationSection,
                "Heading stabilization",
                false,
                new ConfigDescription(
                    "Items you carry keep facing the same way when you turn around, in the world or on the deck of " +
                    "your boat."));
        }

        private static void BindSmallItemConfiguration(ConfigFile config)
        {
            KeepExtendedState = config.Bind(
                SmallItemConfigurationSection,
                "Keep extended state",
                false,
                new ConfigDescription(
                    "A small item in the extended state no longer goes back into your hand after a while without " +
                    "rotation. Needs \"Extended small items rotation\" turned on."));

            KeepPlacementRotation = config.Bind(
                SmallItemConfigurationSection,
                "Keep placement rotation",
                false,
                new ConfigDescription(
                    "Items rotated on furniture no longer reset their orientation after a while when you look away " +
                    "from the furniture surface, and keep it when you drop them or put them away. Needs \"Neat item " +
                    "placement\" turned on."));

            PlacementReach = config.Bind(
                SmallItemConfigurationSection,
                "Placement reach",
                1.8f,
                new ConfigDescription(
                    "Distance in meters from you to furniture to place an item on it. The game's default is 1.8 m. " +
                    "Needs \"Neat item placement\" turned on.",
                    new AcceptableValueRange<float>(1.2f, 1.8f)));
        }

        private static void BindWallAttachmentConfiguration(ConfigFile config)
        {
            WallAttachmentReach = config.Bind(
                WallAttachmentConfigurationSection,
                "Wall attachment reach",
                1.1f,
                new ConfigDescription(
                    "Distance in meters from the held item to a wall to activate the wall attachment mechanic. You " +
                    "can increase the reach by moving the item farther from you. The game's default is 1.3 m. " +
                    "Needs \"Easy wall hanging\" turned on.",
                    new AcceptableValueRange<float>(0.3f, 1.8f)));
        }

        private static void BindItemRotationConfiguration(ConfigFile config)
        {
            RotationSensitivity = config.Bind(
                ItemRotationConfigurationSection,
                "Rotation sensitivity",
                2.0f,
                new ConfigDescription(
                    "How fast items rotate with mouse movement.",
                    new AcceptableValueRange<float>(0.5f, 10f)));

            SwitchTurnRollAxes = config.Bind(
                ItemRotationConfigurationSection,
                "Switch turn/roll axes",
                false,
                new ConfigDescription(
                    "Left/right mouse movement turns items around the vertical instead of rolling them, and the " +
                    "other way round while you hold the secondary rotation key."));

            LockTilt = config.Bind(
                ItemRotationConfigurationSection,
                "Lock tilt",
                TiltLock.OnAxisSwap,
                new ConfigDescription(
                    "Up/down mouse movement doesn't tilt items: with \"Without Secondary Rotation\" while you hold " +
                    "only the modifier key, with \"On Secondary Rotation\" while you hold the secondary rotation key; " +
                    "with \"Off\", tilting works in both cases."));

            KeepTurningLevel = config.Bind(
                ItemRotationConfigurationSection,
                "Keep turning level",
                true,
                new ConfigDescription(
                    "Items turn around the vertical, or the deck's vertical on a boat, so turning doesn't depend on " +
                    "where you look."));

            KeepRollingLevel = config.Bind(
                ItemRotationConfigurationSection,
                "Keep rolling level",
                true,
                new ConfigDescription(
                    "Items roll around a level axis, following the deck on a boat, so rolling doesn't depend on " +
                    "where you look."));

            KeepTiltingLevel = config.Bind(
                ItemRotationConfigurationSection,
                "Keep tilting level",
                true,
                new ConfigDescription(
                    "On a boat, items tilt around an axis level with the deck instead of with the horizon."));

            KeepLegacyRotationLevel = config.Bind(
                ItemRotationConfigurationSection,
                "Keep legacy rotation level",
                true,
                new ConfigDescription(
                    "\"Keep turning level\", \"Keep rolling level\" and \"Keep tilting level\" also apply to the " +
                    "game's own scroll rotation and NANDTweaks' third axis."));
        }

        private static void BindKeys(ConfigFile config)
        {
            RotationModifierKey = config.Bind(
                KeysSection,
                "Rotation modifier key",
                new KeyboardShortcut(KeyCode.LeftAlt),
                new ConfigDescription(
                    "The key or mouse button you hold to rotate the held item with the mouse and in the mod's other " +
                    "key combinations."));

            SecondaryRotationKey = config.Bind(
                KeysSection,
                "Secondary rotation key",
                new KeyboardShortcut(KeyCode.Q),
                new ConfigDescription(
                    "Hold it and move the mouse to rotate items on the secondary axis: left/right movement turns " +
                    "them instead of rolling them, or rolls them with \"Switch turn/roll axes\" on."));

            SecondaryRotationWithModifierKey = config.Bind(
                KeysSection,
                "Secondary rotation with modifier key",
                false,
                new ConfigDescription(
                    "The secondary rotation key works only while you hold the modifier key."));

            ResetOrientationKey = config.Bind(
                KeysSection,
                "Reset orientation key",
                new KeyboardShortcut(KeyCode.Mouse2),
                new ConfigDescription(
                    "Press it to reset the orientation of the held item, including while placing it on furniture or " +
                    "hanging it on a wall; a small item returns to its vanilla state in your hand."));

            ResetOrientationWithModifierKey = config.Bind(
                KeysSection,
                "Reset orientation with modifier key",
                false,
                new ConfigDescription(
                    "The reset key works only while you hold the modifier key."));
        }

        private static void BindController(ConfigFile config)
        {
            RightStickRotation = config.Bind(
                ControllerSection,
                "Right stick rotation",
                true,
                new ConfigDescription(
                    "Hold the modifier or the secondary rotation button and move the right stick to rotate the item " +
                    "in your hand. When off, the game's original rotation works, and \"rotate held item\" is used " +
                    "as the modifier button."));

            ControllerRotationSensitivity = config.Bind(
                ControllerSection,
                "Rotation sensitivity",
                4.0f,
                new ConfigDescription(
                    "How fast items rotate with the right stick. Needs \"Right stick rotation\" turned on.",
                    new AcceptableValueRange<float>(0.5f, 10f)));

            ControllerModifierButton = config.Bind(
                ControllerSection,
                "Modifier button",
                ControllerButton.Default,
                new ConfigDescription(
                    "The button you hold to rotate the held item with the right stick and in the mod's other button " +
                    "combinations. Default uses the game's \"scroll down\" button. Needs \"Right stick rotation\" " +
                    "turned on."));

            ControllerSecondaryButton = config.Bind(
                ControllerSection,
                "Secondary rotation button",
                ControllerButton.Default,
                new ConfigDescription(
                    "Hold it and move the right stick to rotate items on the secondary axis. Default uses the " +
                    "game's \"scroll up\" button. Needs \"Right stick rotation\" turned on."));

            ControllerResetButton = config.Bind(
                ControllerSection,
                "Reset button",
                ControllerButton.Default,
                new ConfigDescription(
                    "Press it while you hold the modifier button to reset the orientation of the held item. Default " +
                    "uses the game's \"throw held item\" button."));

            ControllerType = config.Bind(
                ControllerSection,
                "Controller type",
                ControllerKind.Auto,
                new ConfigDescription(
                    "The controller whose button names the hints and these settings show."));
            ControllerType.SettingChanged += (sender, args) => ConfigurationManagerCompat.RebuildSettingList();
        }

        private static void BindAxisInversion(ConfigFile config)
        {
            InvertVertical = config.Bind(
                AxisInversionSection,
                "Invert vertical",
                false,
                new ConfigDescription(
                    "Reverses which way up/down mouse movement tilts items."));

            InvertRoll = config.Bind(
                AxisInversionSection,
                "Invert roll",
                false,
                new ConfigDescription(
                    "Reverses which way left/right mouse movement rolls items."));

            InvertTurn = config.Bind(
                AxisInversionSection,
                "Invert turn",
                false,
                new ConfigDescription(
                    "Reverses which way left/right mouse movement turns the held item around the vertical, with " +
                    "\"Switch turn/roll axes\" or the secondary rotation key."));

            InvertHangingTurn = config.Bind(
                AxisInversionSection,
                "Invert hanging turn",
                false,
                new ConfigDescription(
                    "Reverses which way left/right mouse movement turns an item in wall-hanging mode while you hold " +
                    "the secondary rotation key."));
        }

        private static void BindWeightSimulation(ConfigFile config)
        {
            RotationInertiaEnabled = config.Bind(
                WeightSimulationSection,
                "Rotation inertia",
                true,
                new ConfigDescription(
                    "Makes you feel the weight of the held item: heavier items take a moment to get going and drift " +
                    "to a stop when you rotate them. Turn it off for instant 1:1 response."));

            WeightPreset = config.Bind(
                WeightSimulationSection,
                "Weight preset",
                RotationWeightPreset.Standard,
                new ConfigDescription(
                    "How strongly items feel weighted while rotating. Standard is the full effect; Light is " +
                    "a much subtler version."));
        }
    }
}
