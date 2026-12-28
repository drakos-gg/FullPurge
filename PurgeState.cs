using Dalamud.Plugin.Services;

namespace FullPurge;

/// <summary>Decides what FullPurge does right now, from the settings, the current zone, and <c>/fullpurge off</c>.</summary>
internal sealed class PurgeState(Configuration config, IClientState clientState, IDutyState dutyState)
{
    /// <summary>Changed by <c>/fullpurge off</c> and <c>on</c>. It is never saved, so the plugin always starts on.</summary>
    public bool IsOn { get; set; } = true;

    public bool FiltersChat => IsOn && AppliesHere(config.Chat);

    public bool HidesPartyRows => IsOn && AppliesHere(config.PartyList);

    public bool HidesCrystallineConflictRows => IsOn && config.HideCrystallineConflictRows;

    public bool HidesCharacters => IsOn && AppliesHere(config.Characters);

    private bool AppliesHere(HidingOption option)
    {
        if (!option.Enabled)
            return false;

        if (clientState.IsPvPExcludingDen)
            return option.InPvp;

        var inDuty = dutyState.ContentFinderCondition.RowId != 0;
        return !inDuty || option.InDuties;
    }
}
