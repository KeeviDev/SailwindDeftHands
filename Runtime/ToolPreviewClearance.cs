using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Poses a held tool that <see cref="ToolAtFurniture.IsPreviewedAtWork"/> where the game previews it at the table
    /// or other surface for items it is aimed at, moved toward the holder's eyes so that its swing doesn't reach into
    /// the surface.
    /// </summary>
    internal static class ToolPreviewClearance
    {
        /// <summary>
        /// Marks the lowest heldRotationOffset, in degrees, the hammer and the hatchet swing through while they lock or
        /// chop an item.
        /// </summary>
        private const float SwingMinAngle = -95f;

        /// <summary>
        /// Marks the highest heldRotationOffset, in degrees, the hammer and the hatchet swing through while they lock
        /// or chop an item.
        /// </summary>
        private const float SwingMaxAngle = -35f;

        /// <summary>
        /// Sets the step, in degrees, at which the swing is sampled to find how deep the tool reaches.
        /// </summary>
        private const float SwingSampleStep = 5f;

        /// <summary>Limits how close, in metres, a tool is moved toward the holder's eyes.</summary>
        private const float MinDistanceFromEyes = 0.3f;

        private static ShipItem measuredTool;

        /// <summary>
        /// Holds the corners of the box around the measured tool's meshes, relative to its pivot in its unscaled
        /// rotation.
        /// </summary>
        private static Vector3[] meshCorners = { Vector3.zero };

        /// <summary>
        /// Holds the tilt, in degrees, the measured tool was posed at in the frame <see cref="lastTiltFrame"/>.
        /// </summary>
        private static float lastTilt;

        private static int lastTiltFrame = -1;

        /// <summary>
        /// Poses the item <paramref name="holder"/> holds as the game previews it at the point its look ray hit, when
        /// it <see cref="ToolAtFurniture.IsPreviewedAtWork"/>, moved toward the holder's eyes until no part of it
        /// reaches into the surface over its swing or at its current tilt, unless that tilt left the swing only this
        /// frame, or until it comes <see cref="MinDistanceFromEyes"/> from the eyes. Must be called right after the
        /// holder places the held item for the frame.
        /// </summary>
        public static void PoseHeldTool(GoPointer holder)
        {
            if (!(holder.GetHeldItem() is ShipItem tool)
                || !ToolAtFurniture.IsPreviewedAtWork(tool)
                || !SurfaceAim.TryGetHit(out Vector3 point, out Vector3 normal))
                return;

            Measure(tool);
            Transform eyes = holder.transform;
            Vector3 pivot = point + Vector3.up * tool.furniturePlaceHeight;
            float height = Vector3.Dot(pivot - point, normal);
            float tilt = CountTilt(tool.heldRotationOffset);
            float clearance = Mathf.Max(0f, GetSwingDepth(eyes.rotation, tilt, normal) - height);
            tool.transform.SetPositionAndRotation(
                MoveOutOfSurface(pivot, clearance, normal, eyes.position),
                eyes.rotation * Quaternion.Euler(tool.heldRotationOffset, 0f, 0f));
        }

        public static void ForgetMeasuredTool()
        {
            measuredTool = null;
        }

        /// <summary>
        /// Returns <paramref name="pivot"/> moved toward <paramref name="eyes"/>, so that it stays at the same spot on
        /// screen, until it lies <paramref name="clearance"/> metres farther out of the surface with
        /// <paramref name="normal"/> or <see cref="MinDistanceFromEyes"/> from the eyes, whichever comes first.
        /// </summary>
        private static Vector3 MoveOutOfSurface(Vector3 pivot, float clearance, Vector3 normal, Vector3 eyes)
        {
            Vector3 towardEyes = (eyes - pivot).normalized;
            float facing = Vector3.Dot(towardEyes, normal);
            if (facing <= 0f)
                return pivot;

            float room = Mathf.Max(0f, Vector3.Distance(eyes, pivot) - MinDistanceFromEyes);
            return pivot + towardEyes * Mathf.Min(clearance / facing, room);
        }

        /// <summary>
        /// Remembers <paramref name="tilt"/>, the measured tool's tilt this frame, and returns the tilt whose depth
        /// counts: <paramref name="tilt"/> clamped to the swing when the tool was posed within the swing in the frame
        /// before, or <paramref name="tilt"/> itself otherwise.
        /// </summary>
        private static float CountTilt(float tilt)
        {
            bool wasInSwing = lastTiltFrame == Time.frameCount - 1
                && lastTilt >= SwingMinAngle
                && lastTilt <= SwingMaxAngle;
            lastTilt = tilt;
            lastTiltFrame = Time.frameCount;
            return wasInSwing ? Mathf.Clamp(tilt, SwingMinAngle, SwingMaxAngle) : tilt;
        }

        /// <summary>
        /// Returns how far, in metres, the measured tool reaches behind its pivot along -<paramref name="normal"/> at
        /// most, held in <paramref name="view"/> anywhere over its swing or at <paramref name="currentTilt"/>.
        /// </summary>
        private static float GetSwingDepth(Quaternion view, float currentTilt, Vector3 normal)
        {
            float depth = GetDepth(view * Quaternion.Euler(currentTilt, 0f, 0f), normal);
            for (float angle = SwingMinAngle; angle <= SwingMaxAngle; angle += SwingSampleStep)
                depth = Mathf.Max(depth, GetDepth(view * Quaternion.Euler(angle, 0f, 0f), normal));

            return depth;
        }

        /// <summary>
        /// Returns how far, in metres, the measured tool turned to <paramref name="rotation"/> reaches behind its pivot
        /// along -<paramref name="normal"/>.
        /// </summary>
        private static float GetDepth(Quaternion rotation, Vector3 normal)
        {
            float depth = float.MinValue;
            foreach (Vector3 corner in meshCorners)
                depth = Mathf.Max(depth, -Vector3.Dot(rotation * corner, normal));

            return depth;
        }

        private static void Measure(ShipItem tool)
        {
            if (tool == measuredTool)
                return;

            measuredTool = tool;
            meshCorners = FindMeshCorners(tool.transform);
            lastTiltFrame = -1;
        }

        /// <summary>
        /// Returns the corners of the box around the meshes of <paramref name="item"/>, relative to its pivot in its
        /// unscaled rotation, or only the pivot when it has no meshes.
        /// </summary>
        private static Vector3[] FindMeshCorners(Transform item)
        {
            Quaternion toItem = Quaternion.Inverse(item.rotation);
            bool hasBounds = false;
            var bounds = new Bounds();
            foreach (MeshFilter meshFilter in item.GetComponentsInChildren<MeshFilter>())
            {
                if (meshFilter.sharedMesh == null)
                    continue;

                foreach (Vector3 corner in GetCorners(meshFilter.sharedMesh.bounds))
                {
                    Vector3 offset = toItem * (meshFilter.transform.TransformPoint(corner) - item.position);
                    if (hasBounds)
                    {
                        bounds.Encapsulate(offset);
                    }
                    else
                    {
                        bounds = new Bounds(offset, Vector3.zero);
                        hasBounds = true;
                    }
                }
            }

            return hasBounds ? GetCorners(bounds) : new[] { Vector3.zero };
        }

        private static Vector3[] GetCorners(Bounds bounds)
        {
            var corners = new Vector3[8];
            for (int i = 0; i < corners.Length; i++)
            {
                var sign = new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f);
                corners[i] = bounds.center + Vector3.Scale(bounds.extents, sign);
            }

            return corners;
        }
    }
}
