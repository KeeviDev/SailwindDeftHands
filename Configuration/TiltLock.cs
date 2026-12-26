using System.ComponentModel;

namespace DeftHands.Configuration
{
    /// <summary>
    /// Selects while which keys up/down mouse movement leaves big items at their tilt.
    /// </summary>
    public enum TiltLock
    {
        Off,

        [Description("Without Secondary Rotation")]
        WithoutAxisSwap,

        [Description("On Secondary Rotation")]
        OnAxisSwap
    }
}
