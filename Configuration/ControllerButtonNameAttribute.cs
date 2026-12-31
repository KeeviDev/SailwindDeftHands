using System;
using System.ComponentModel;

namespace DeftHands.Configuration
{
    /// <summary>
    /// Makes Configuration Manager show a <see cref="ControllerButton"/> as it is marked on the player's
    /// controller.
    /// </summary>
    [AttributeUsage(AttributeTargets.Field)]
    internal sealed class ControllerButtonNameAttribute : DescriptionAttribute
    {
        private readonly ControllerButton button;

        public ControllerButtonNameAttribute(ControllerButton button)
        {
            this.button = button;
        }

        /// <summary>Gets the button's name or symbol, as rich text.</summary>
        public override string Description => ControllerNames.InSettings(button);
    }
}
