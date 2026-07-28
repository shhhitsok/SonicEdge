namespace SonicEdge.Gaming.Services;

/// <summary>Disables the offline maps update/sync service — dead weight if you never use the Maps app.</summary>
public class MapsBrokerTweak : ServiceDisableTweak
{
    protected override string ServiceName => "MapsBroker";

    public override string Id => "maps-broker";
    public override string Name => "Disable offline maps service (MapsBroker)";
    public override string Description => "Stops offline map downloads/sync. Only matters if you use the Windows Maps app offline.";
}
