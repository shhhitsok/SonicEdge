namespace SonicEdge.Gaming.Services;

/// <summary>Disables the touch keyboard/handwriting service — pointless on a desktop without a touchscreen.</summary>
public class TouchKeyboardTweak : ServiceDisableTweak
{
    protected override string ServiceName => "TabletInputService";
    protected override int DefaultStartMode => 3; // Manual (trigger-started) on stock Windows

    public override string Id => "touch-keyboard";
    public override string Name => "Disable touch keyboard service";
    public override string Description => "Stops the touch keyboard and handwriting service. Trade-off: on-screen/touch keyboard won't work while disabled.";
}
