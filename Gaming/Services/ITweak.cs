namespace SonicEdge.Gaming.Services;

/// <summary>
/// A single reversible system tweak. Implementations must never throw out of
/// Apply/Revert/IsApplied for expected failures (missing keys, access issues) —
/// log and continue instead. The values returned by <see cref="CaptureCurrentState"/>
/// are persisted once as the user's baseline and handed back to
/// <see cref="Revert"/> verbatim.
/// </summary>
public interface ITweak
{
    /// <summary>Stable identifier used as the key in the backup file.</summary>
    string Id { get; }

    string Name { get; }

    string Description { get; }

    /// <summary>Group header the tweak is listed under in the UI.</summary>
    string Category { get; }

    /// <summary>True for tweaks with a real security trade-off (extra confirmation in the UI).</summary>
    bool IsRisky { get; }

    /// <summary>True if a reboot is needed before the change fully takes effect.</summary>
    bool RequiresReboot { get; }

    /// <summary>
    /// Snapshot of every value this tweak is about to change, before it is changed.
    /// A null value means "did not exist" so Revert knows to delete rather than restore.
    /// </summary>
    Dictionary<string, string?> CaptureCurrentState();

    void Apply(Action<string> log);

    /// <summary>Restore the values captured by <see cref="CaptureCurrentState"/>.</summary>
    void Revert(Dictionary<string, string?> originalValues, Action<string> log);

    /// <summary>Best-effort check of whether the tweak is currently in effect.</summary>
    bool IsApplied();
}
