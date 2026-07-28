namespace SonicEdge.Gaming.Services;

/// <summary>
/// Disables the Windows Search indexer (WSearch). Frees background disk I/O,
/// but Start-menu and Explorer file search become noticeably slower and less
/// complete while it is off.
/// </summary>
public class SearchIndexingTweak : ServiceDisableTweak
{
    protected override string ServiceName => "WSearch";

    public override string Id => "search-indexing";
    public override string Name => "Disable Search indexing (WSearch)";
    public override string Description => "Stops background file indexing. Trade-off: Start-menu and Explorer file search get slower until re-enabled.";
}
