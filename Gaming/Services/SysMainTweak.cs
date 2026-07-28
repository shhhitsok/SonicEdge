namespace SonicEdge.Gaming.Services;

/// <summary>
/// Disables the SysMain (Superfetch) service, which preloads frequently used
/// apps into RAM. On SSD systems its benefit is small; on some machines it
/// causes background disk/CPU churn. Trade-off: non-game apps may launch
/// slightly slower with it off.
/// </summary>
public class SysMainTweak : ServiceDisableTweak
{
    protected override string ServiceName => "SysMain";

    public override string Id => "sysmain";
    public override string Name => "Disable SysMain (Superfetch)";
    public override string Description => "Stops the app-preloading service. Frees background disk/CPU churn; everyday apps may start slightly slower.";
}
