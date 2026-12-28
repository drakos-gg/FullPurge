using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace FullPurge.Hiding;

/// <summary>
/// Hides blacklisted players from one Crystalline Conflict team list. Their slot stays empty, so nobody else's row moves
/// during a match.
/// </summary>
internal sealed unsafe class CrystallineConflictHider(string windowName, PurgeState state, IAddonLifecycle lifecycle, IGameGui gameGui)
    : WindowRowHider(windowName, lifecycle, gameGui)
{
    /// <summary>Every team list window the game defines. Each shows one team, and a match opens the ones it needs.</summary>
    public static readonly string[] WindowNames = ["PvPMKSPartyList1", "PvPMKSPartyList2", "PvPMKSPartyList3"];

    private const int TeamSize = 5;
    private const uint FirstRowNodeId = 6;

    // Which team the window shows: 0 or 1.
    private const int TeamAtkValue = 3;

    // Where the game keeps each team in the number array these windows read. A team starts with some shared numbers, then
    // the order its players are listed in, then one block per player.
    private const int FirstTeamStart = 10;
    private const int TeamStride = 296;
    private const int RowOrderOffset = 11;
    private const int PlayerStride = 56;
    private const int EntityIdOffset = 17;

    protected override void HideRows(AtkUnitBase* window, NodeEdits edits)
    {
        if (!state.HidesCrystallineConflictRows || window->AtkValuesCount <= TeamAtkValue)
            return;

        var team = window->AtkValues[TeamAtkValue].UInt;
        var numbers = AtkStage.Instance()->GetNumberArrayData(NumberArrayType.PvPMKS);
        if (team > 1 || numbers == null || numbers->Size < FirstTeamStart + TeamStride * 2)
            return;

        var teamStart = FirstTeamStart + (int)team * TeamStride;
        for (var row = 0; row < TeamSize; row++)
        {
            var player = numbers->IntArray[teamStart + RowOrderOffset + row];
            var node = window->GetNodeById(FirstRowNodeId + (uint)row);
            if (player is < 0 or >= TeamSize || node == null)
                continue;

            var entityId = (uint)numbers->IntArray[teamStart + player * PlayerStride + EntityIdOffset];
            if (Blacklist.ContainsEntity(entityId))
                edits.Hide(node);
        }
    }
}
