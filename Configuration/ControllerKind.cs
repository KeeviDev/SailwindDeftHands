using System.ComponentModel;

namespace DeftHands.Configuration
{
    /// <summary>
    /// Says whose button names the hints and the settings show.
    /// </summary>
    public enum ControllerKind
    {
        /// <summary>A PlayStation controller when Steam lists one, otherwise an Xbox controller.</summary>
        Auto,
        Xbox,

        [Description("PlayStation")]
        PlayStation
    }
}
