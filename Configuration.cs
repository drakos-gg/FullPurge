using Dalamud.Configuration;

namespace FullPurge;

public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    // The settings are fields so the window can pass them to its switches by reference.
    public HidingOption Chat = new() { Enabled = true, InDuties = true, InPvp = true };
    public HidingOption PartyList = new();
    public bool HideCrystallineConflictRows;
    public HidingOption Characters = new();
}

/// <summary>Something FullPurge can hide. When enabled it always applies in the open world.</summary>
public sealed class HidingOption
{
    public bool Enabled;
    public bool InDuties;
    public bool InPvp;
}
