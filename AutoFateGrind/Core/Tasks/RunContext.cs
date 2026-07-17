using AutoFateGrind.Core.Modes;

namespace AutoFateGrind.Core.Tasks;

// Resolved per-run overrides captured when a run starts. Each field is nullable: a null field means the
// category was not overridden and the live Plugin.Cfg value is used instead. Immutable for the run.
internal sealed record RunSnapshot
{
    public IFateGrindMode? Mode { get; init; }
    public int? TargetGemstoneCount { get; init; }
    public int? TargetFateCount { get; init; }
    public int? TargetMinutes { get; init; }
    public bool? ApplyClassOnStart { get; init; }
    public IReadOnlyList<ClassQueueEntry>? ClassQueue { get; init; }
    public IReadOnlySet<uint>? AvoidFateIds { get; init; }
}

// Effective run settings for the categories an external caller can override for a single run. While a run
// holds a snapshot, those categories read the snapshot; otherwise they read live Plugin.Cfg, so idle
// behaviour is identical to a build without this seam. Only ever mutated on the framework thread, from the
// controller's start/stop, so no synchronisation is required on the field.
internal static class RunContext
{
    private static RunSnapshot? active;

    public static void Begin(RunSnapshot snapshot) => active = snapshot;
    public static void End() => active = null;

    public static IFateGrindMode ActiveMode => active?.Mode ?? Plugin.Cfg.ActiveMode;
    public static int TargetGemstoneCount => active?.TargetGemstoneCount ?? Plugin.Cfg.TargetGemstoneCount;
    public static int TargetFateCount => active?.TargetFateCount ?? Plugin.Cfg.TargetFateCount;
    public static int TargetMinutes => active?.TargetMinutes ?? Plugin.Cfg.TargetMinutes;

    public static bool ApplyClassOnStart => active?.ApplyClassOnStart ?? Plugin.Cfg.ApplyClassOnStart;
    public static IReadOnlyList<ClassQueueEntry> ClassQueue => active?.ClassQueue ?? Plugin.Cfg.ClassQueue;

    // An override avoid-set is pre-unioned with Plugin.Cfg.BlacklistedFateIds at capture, so it augments
    // the user's flat blacklist (including the built-in broken-FATE defaults) rather than replacing it.
    public static IReadOnlySet<uint> BlacklistedFateIds => active?.AvoidFateIds ?? Plugin.Cfg.BlacklistedFateIds;

    // The per-type blacklist is never overridden: the IPC avoid-list is flat-id only, and passing the live
    // config through keeps the user's per-type bans and the mid-run ban button working during any run.
    public static IReadOnlyDictionary<int, HashSet<uint>> BlacklistedTypeIds => Plugin.Cfg.BlacklistedTypeIds;
}
