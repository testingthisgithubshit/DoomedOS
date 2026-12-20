namespace Tiny11Builder.Core.Tests;

/// <summary>Reasons for upstream tests that exercise behaviour this fork deliberately locks out.</summary>
internal static class ForkSkips
{
    public const string Core =
        "Tiny11 Core (Defender off, Windows Update off, WinSxS pruning) is refused by LockedComponents in this fork. " +
        "LockedComponentGuardTests covers the refusal.";

    public const string ComponentPayload =
        "Custom WinSxS component-payload removal is refused by LockedComponents in this fork (servicing stack is locked). " +
        "LockedComponentGuardTests covers the refusal.";
}
