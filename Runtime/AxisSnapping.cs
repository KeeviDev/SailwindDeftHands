using UnityEngine;

namespace DeftHands.Runtime
{
    /// <summary>
    /// Keeps a stroke of mouse movement that starts mostly left/right or up/down on that direction, so that slight
    /// movement to the side doesn't turn the item, and leaves diagonal strokes free. Movement to the side that keeps up
    /// over a window breaks the lock and is given back. A stroke ends when the mouse rests for <see cref="RestTime"/>
    /// seconds or on <see cref="Reset"/>.
    /// </summary>
    internal sealed class AxisSnapping
    {
        /// <summary>The direction a stroke is kept on.</summary>
        public enum StrokeAxis
        {
            Undecided,
            Horizontal,
            Vertical,
            Free
        }

        /// <summary>Movement, in the game's mouse axis units, a stroke makes before its direction is chosen.</summary>
        private const float ChoiceDistance = 1.5f;

        /// <summary>Degrees from left/right or up/down within which a stroke's start locks it there.</summary>
        private const float LockAngle = 25f;

        /// <summary>Degrees from the locked direction beyond which the movement of a window breaks the lock.</summary>
        private const float BreakAngle = 20f;

        /// <summary>
        /// Movement, in the game's mouse axis units, along or across the locked direction after which a window closes.
        /// </summary>
        private const float WindowDistance = 3f;

        /// <summary>Seconds without mouse movement after which the next movement starts a new stroke.</summary>
        private const float RestTime = 0.25f;

        private static readonly float LockSlope = Mathf.Tan(LockAngle * Mathf.Deg2Rad);

        private static readonly float BreakSlope = Mathf.Tan(BreakAngle * Mathf.Deg2Rad);

        /// <summary>The movement of the stroke so far, while its direction is undecided.</summary>
        private Vector2 strokeMovement;

        /// <summary>The left/right movement held back while the stroke's direction is undecided.</summary>
        private float horizontalHeld;

        /// <summary>The distance moved along the locked direction in the current window.</summary>
        private float alongInWindow;

        /// <summary>The movement across the locked direction held back in the current window.</summary>
        private float acrossInWindow;

        private float lastMoveTime = float.NegativeInfinity;

        /// <summary>Gets the direction the current stroke is kept on.</summary>
        public StrokeAxis Axis { get; private set; }

        /// <summary>Ends the current stroke, dropping the movement held back in it.</summary>
        public void Reset()
        {
            Axis = StrokeAxis.Undecided;
            strokeMovement = Vector2.zero;
            horizontalHeld = 0f;
            ClearWindow();
        }

        /// <summary>
        /// Returns <paramref name="input"/>, this frame's mouse movement, as the stroke takes it: whole while the
        /// stroke's direction is undecided or free; along the locked direction only while locked, plus the movement
        /// held back across it in the frame the lock breaks.
        /// </summary>
        /// <param name="decidesInHand">Whether the stroke decides if a small item stays in the hand: its left/right
        /// movement is held back until its direction is chosen, then given back unless it is up/down.</param>
        public Vector2 Filter(Vector2 input, bool decidesInHand)
        {
            if (input == Vector2.zero)
                return input;

            float now = Time.unscaledTime;
            if (now - lastMoveTime >= RestTime)
                Reset();

            lastMoveTime = now;
            switch (Axis)
            {
                case StrokeAxis.Undecided:
                    return Choose(input, decidesInHand);
                case StrokeAxis.Free:
                    return input;
                default:
                    return KeepOnAxis(input);
            }
        }

        /// <summary>
        /// Adds <paramref name="input"/> to the undecided stroke and, once it has moved far enough, locks it to
        /// left/right or up/down when it runs within <see cref="LockAngle"/> of either, and frees it otherwise. Returns
        /// the input with its left/right movement held back while <paramref name="holdsHorizontal"/> and the direction
        /// is undecided, and with the held-back movement given back once it is chosen, unless up/down.
        /// </summary>
        private Vector2 Choose(Vector2 input, bool holdsHorizontal)
        {
            strokeMovement += input;
            if (holdsHorizontal)
            {
                horizontalHeld += input.x;
                input.x = 0f;
            }

            if (strokeMovement.magnitude < ChoiceDistance)
                return input;

            float horizontal = Mathf.Abs(strokeMovement.x);
            float vertical = Mathf.Abs(strokeMovement.y);
            if (vertical <= LockSlope * horizontal)
                Axis = StrokeAxis.Horizontal;
            else if (horizontal <= LockSlope * vertical)
                Axis = StrokeAxis.Vertical;
            else
                Axis = StrokeAxis.Free;

            if (Axis != StrokeAxis.Vertical)
                input.x += horizontalHeld;

            strokeMovement = Vector2.zero;
            horizontalHeld = 0f;
            ClearWindow();
            return input;
        }

        /// <summary>
        /// Returns the part of <paramref name="input"/> along the locked direction and holds back the part across it.
        /// When a window closes with the held-back movement more than <see cref="BreakAngle"/> off the locked
        /// direction, gives it back and locks the stroke to the other direction when it runs within
        /// <see cref="LockAngle"/> of that, or frees it.
        /// </summary>
        private Vector2 KeepOnAxis(Vector2 input)
        {
            bool isHorizontal = Axis == StrokeAxis.Horizontal;
            float along = isHorizontal ? input.x : input.y;
            alongInWindow += Mathf.Abs(along);
            acrossInWindow += isHorizontal ? input.y : input.x;

            Vector2 output = isHorizontal ? new Vector2(along, 0f) : new Vector2(0f, along);
            float across = Mathf.Abs(acrossInWindow);
            if (alongInWindow < WindowDistance && across < WindowDistance)
                return output;

            if (across > BreakSlope * alongInWindow)
            {
                output += isHorizontal ? new Vector2(0f, acrossInWindow) : new Vector2(acrossInWindow, 0f);
                bool runsAcross = alongInWindow <= LockSlope * across;
                Axis = !runsAcross
                    ? StrokeAxis.Free
                    : isHorizontal ? StrokeAxis.Vertical : StrokeAxis.Horizontal;
            }

            ClearWindow();
            return output;
        }

        private void ClearWindow()
        {
            alongInWindow = 0f;
            acrossInWindow = 0f;
        }
    }
}
