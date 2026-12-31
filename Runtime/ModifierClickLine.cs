using DeftHands.Utils;
using HarmonyLib;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Shows a line of the controls hint for a click with the rotation modifier key held, one line above the game's
    /// pickup key line: the line's text, the rotation modifier key's name and a copy of the pickup key's icon.
    /// </summary>
    internal static class ModifierClickLine
    {
        /// <summary>Gap, in the look text's units, between the modifier key's name and the pickup key's icon.</summary>
        private const float IconGap = 0.015f;

        private static readonly AccessTools.FieldRef<LookUI, TextMesh> PickupKeyText =
            ReflectionUtils.FindFieldRef<LookUI, TextMesh>("textLicon");

        private static readonly AccessTools.FieldRef<LookUI, TextMesh> UseKeyText =
            ReflectionUtils.FindFieldRef<LookUI, TextMesh>("textRIcon");

        private static readonly AccessTools.FieldRef<LookUI, Renderer> PickupKeyIcon =
            ReflectionUtils.FindFieldRef<LookUI, Renderer>("mouseLIcon");

        /// <summary>The look UI the copies below belong to.</summary>
        private static LookUI copiesOwner;

        /// <summary>Whether the pickup key's icon could not be copied, so that the line is never shown.</summary>
        private static bool cannotCopy;

        /// <summary>A copy of the pickup key's name, one line above it.</summary>
        private static TextMesh keyTextCopy;

        /// <summary>A copy of the pickup key's mouse icon, one line above it.</summary>
        private static Renderer keyIconCopy;

        /// <summary>The mesh <see cref="keyIconCopy"/> draws.</summary>
        private static MeshFilter keyIconMesh;

        /// <summary>The renderer of the game's own pickup key name.</summary>
        private static Renderer keyTextRenderer;

        /// <summary>The rotation modifier key's name, left of the pickup key's mouse icon copy.</summary>
        private static TextMesh modifierText;

        /// <summary>
        /// Adds <paramref name="line"/> right above the pickup key's line of <paramref name="controlsText"/> of
        /// <paramref name="lookUI"/>, with the rotation modifier key's name and a copy of the pickup key next to it, and
        /// returns whether it did: not while the game's controls text is off, the text has no pickup key line, the
        /// device the player used last has no rotation modifier or the pickup key's icon can't be copied.
        /// </summary>
        public static bool TryAdd(LookUI lookUI, TextMesh controlsText, string line)
        {
            string modifierName = HintKeys.ClickModifier;
            if (!Settings.controlsTextEnabled
                || controlsText == null
                || modifierName.Length == 0)
                return false;

            List<string> lines = controlsText.text.Split('\n').ToList();
            if (lines.Count < 2 || !TryMakeCopies(lookUI))
                return false;

            lines.Insert(lines.Count - 2, line);
            controlsText.text = string.Join("\n", lines);
            ShowKeys(lookUI, modifierName);
            return true;
        }

        /// <summary>
        /// Returns the line of the controls <paramref name="text"/> that stands by the pickup key, the second from the
        /// bottom, or an empty string when the text has fewer than two lines.
        /// </summary>
        public static string GetPickupKeyLine(string text)
        {
            string[] lines = text.Split('\n');
            return lines.Length < 2 ? "" : lines[lines.Length - 2];
        }

        /// <summary>Hides the keys of the line from <paramref name="lookUI"/>.</summary>
        public static void Hide(LookUI lookUI)
        {
            if (lookUI == copiesOwner)
                HideKeys();
        }

        /// <summary>Hides the keys of the line.</summary>
        public static void HideKeys()
        {
            if (keyTextCopy != null)
                keyTextCopy.gameObject.SetActive(false);

            if (modifierText != null)
                modifierText.gameObject.SetActive(false);
        }

        /// <summary>Makes the next line copy the game's pickup key again.</summary>
        public static void ForgetCopies()
        {
            copiesOwner = null;
        }

        /// <summary>
        /// Makes the copies of the pickup key's name and icon and the modifier key's name for
        /// <paramref name="lookUI"/>, and returns whether they exist.
        /// </summary>
        private static bool TryMakeCopies(LookUI lookUI)
        {
            if (lookUI == copiesOwner && keyTextCopy != null && keyIconCopy != null && modifierText != null)
                return true;

            if (cannotCopy || PickupKeyText == null || UseKeyText == null || PickupKeyIcon == null)
                return false;

            TextMesh keyText = PickupKeyText(lookUI);
            Renderer keyIcon = PickupKeyIcon(lookUI);
            if (keyText == null || keyIcon == null || UseKeyText(lookUI) == null
                || keyIcon.transform.parent != keyText.transform)
                return false;

            Transform parent = keyText.transform.parent;
            keyTextCopy = Object.Instantiate(keyText.gameObject, parent, false).GetComponent<TextMesh>();
            keyTextCopy.name = "DeftHands modifier click key";
            keyIconCopy = keyTextCopy.transform.GetChild(keyIcon.transform.GetSiblingIndex()).GetComponent<Renderer>();
            if (keyIconCopy == null)
            {
                Object.Destroy(keyTextCopy.gameObject);
                keyTextCopy = null;
                cannotCopy = true;
                Plugin.Log.LogWarning(
                    "Could not copy the pickup key's icon - the game may have updated. " +
                    "The controls hints won't show the lines for the rotation modifier key with a click.");
                return false;
            }

            keyIconMesh = keyIconCopy.GetComponent<MeshFilter>();
            keyTextRenderer = keyText.GetComponent<Renderer>();

            modifierText = Object.Instantiate(keyText.gameObject, parent, false).GetComponent<TextMesh>();
            modifierText.name = "DeftHands modifier click modifier";
            foreach (Transform child in modifierText.transform)
            {
                child.gameObject.SetActive(false);
                Object.Destroy(child.gameObject);
            }

            copiesOwner = lookUI;
            return true;
        }

        /// <summary>
        /// Shows the pickup key as the game shows it right now, one line above it, with <paramref name="modifierName"/>
        /// and a plus left of where either of its bindings shows.
        /// </summary>
        private static void ShowKeys(LookUI lookUI, string modifierName)
        {
            TextMesh keyText = PickupKeyText(lookUI);
            Renderer keyIcon = PickupKeyIcon(lookUI);
            Transform space = keyText.transform.parent;
            float lineHeight = keyText.transform.localPosition.y - UseKeyText(lookUI).transform.localPosition.y;
            Vector3 position = keyText.transform.localPosition + Vector3.up * lineHeight;

            keyTextCopy.transform.localPosition = position;
            keyTextCopy.text = keyText.text;
            keyTextCopy.gameObject.SetActive(true);
            keyIconCopy.enabled = keyIcon.enabled;
            keyIconCopy.sharedMaterial = keyIcon.sharedMaterial;

            float leftward = GetLeftward(space);
            float iconReach = keyIconMesh != null && keyIconMesh.sharedMesh != null
                ? GetReach(keyIconMesh.sharedMesh.bounds, keyIconCopy.transform, space, position.x, leftward)
                : 0f;
            float textReach = keyText.text.Length > 0 && keyTextRenderer != null
                ? GetReach(keyTextRenderer.bounds, null, space, position.x, leftward)
                : 0f;
            float modifierX = position.x + leftward * (Mathf.Max(iconReach, textReach) + IconGap);

            modifierText.text = modifierName + " +";
            modifierText.transform.localPosition = new Vector3(modifierX, position.y, position.z);
            modifierText.gameObject.SetActive(true);
        }

        /// <summary>
        /// Returns the sign of the x axis of <paramref name="space"/> that points left on the main camera's screen.
        /// </summary>
        private static float GetLeftward(Transform space)
        {
            Camera camera = Camera.main;
            if (camera == null)
                return -1f;

            float rightOnScreen = camera.WorldToScreenPoint(space.TransformPoint(Vector3.right)).x
                - camera.WorldToScreenPoint(space.position).x;
            return rightOnScreen > 0f ? -1f : 1f;
        }

        /// <summary>
        /// Returns how far the corners of <paramref name="bounds"/> reach left of <paramref name="anchorX"/> on screen,
        /// in the x units of <paramref name="space"/>, or 0 when none does.
        /// </summary>
        /// <param name="boundsSpace">The transform <paramref name="bounds"/> is given in, or null for world
        /// space.</param>
        /// <param name="leftward">The sign of the x axis of <paramref name="space"/> that points left on
        /// screen.</param>
        private static float GetReach(
            Bounds bounds,
            Transform boundsSpace,
            Transform space,
            float anchorX,
            float leftward)
        {
            float reach = 0f;
            for (int corner = 0; corner < 8; corner++)
            {
                var point = new Vector3(
                    (corner & 1) == 0 ? bounds.min.x : bounds.max.x,
                    (corner & 2) == 0 ? bounds.min.y : bounds.max.y,
                    (corner & 4) == 0 ? bounds.min.z : bounds.max.z);
                if (boundsSpace != null)
                    point = boundsSpace.TransformPoint(point);

                reach = Mathf.Max(reach, leftward * (space.InverseTransformPoint(point).x - anchorX));
            }

            return reach;
        }
    }
}
