namespace DeftHands.Configuration
{
    /// <summary>
    /// Names a controller button or trigger the way the game names it on an Xbox controller.
    /// </summary>
    public enum ControllerButton
    {
        /// <summary>The button the game itself uses for the input the setting names.</summary>
        Default,
        None,

        [ControllerButtonName(A)]
        A,

        [ControllerButtonName(B)]
        B,

        [ControllerButtonName(X)]
        X,

        [ControllerButtonName(Y)]
        Y,

        [ControllerButtonName(LB)]
        LB,

        [ControllerButtonName(RB)]
        RB,

        [ControllerButtonName(LT)]
        LT,

        [ControllerButtonName(RT)]
        RT,

        [ControllerButtonName(LeftStick)]
        LeftStick,

        [ControllerButtonName(RightStick)]
        RightStick,

        [ControllerButtonName(Start)]
        Start
    }
}
