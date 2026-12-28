using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Client.UI.Arrays;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace FullPurge.Hiding;

/// <summary>
/// Hides blacklisted players from the party list and closes the gap. Everyone keeps their party number, so targeting
/// keys and <c>&lt;3&gt;</c> still reach the same player.
/// </summary>
internal sealed unsafe class PartyListHider(PurgeState state, IAddonLifecycle lifecycle, IGameGui gameGui)
    : WindowRowHider("_PartyList", lifecycle, gameGui)
{
    private const int PlayerSlots = 8;

    // Eight players, eight AI companions, the chocobo and two pets, one after another in the window.
    private const int AllSlots = 19;

    protected override void HideRows(AtkUnitBase* window, NodeEdits edits)
    {
        if (!state.HidesPartyRows)
            return;

        var partyList = (AddonPartyList*)window;
        var hiddenRows = HideBlacklistedPlayers(partyList, edits);
        if (hiddenRows.Count == 0)
            return;

        for (var slot = 0; slot < AllSlots; slot++)
        {
            var row = Slot(partyList, slot);
            var node = NodeOf(row);
            var hiddenAbove = hiddenRows.Count(hidden => hidden < row->DisplayRow);
            if (node != null && node->IsVisible() && hiddenAbove > 0)
                edits.MoveUp(node, hiddenAbove * partyList->RowHeight);
        }

        MoveLeaderMark(partyList, hiddenRows, edits);

        // The chocobo's timer sits below every player.
        var hiddenHeight = hiddenRows.Count * partyList->RowHeight;
        if (partyList->MpBarSpecialResNode != null && partyList->MpBarSpecialResNode->IsVisible())
            edits.MoveUp(partyList->MpBarSpecialResNode, hiddenHeight);
        if (partyList->BackgroundNineGridNode != null)
            edits.Shorten((AtkResNode*)partyList->BackgroundNineGridNode, hiddenHeight);
    }

    // Returns the display rows it hid. Slot 0 is always the local player, wherever his row is displayed.
    private static List<int> HideBlacklistedPlayers(AddonPartyList* partyList, NodeEdits edits)
    {
        var hiddenRows = new List<int>();
        var hud = AgentHUD.Instance();
        if (hud == null)
            return hiddenRows;

        for (var slot = 1; slot < PlayerSlots && slot < hud->PartyMemberCount; slot++)
        {
            var member = hud->PartyMembers[slot];
            var row = Slot(partyList, slot);
            var node = NodeOf(row);
            if (node == null || row->DisplayRow != member.Index || !Blacklist.ContainsPartyMember(member.ContentId))
                continue;

            edits.Hide(node);
            hiddenRows.Add(row->DisplayRow);
        }

        return hiddenRows;
    }

    // The game moves the crown inside this node. Moving the node itself leaves the crown's own position alone, which
    // DelvUI reads to find the party leader.
    private static void MoveLeaderMark(AddonPartyList* partyList, List<int> hiddenRows, NodeEdits edits)
    {
        var mark = partyList->LeaderMarkResNode;
        var numbers = PartyListNumberArray.Instance();
        if (mark == null || numbers == null)
            return;

        var leaderRow = numbers->PartyLeaderIndex;
        if (hiddenRows.Contains(leaderRow))
            edits.Hide(mark);
        else
            edits.MoveUp(mark, hiddenRows.Count(hidden => hidden < leaderRow) * partyList->RowHeight);
    }

    private static AddonPartyList.PartyListMemberStruct* Slot(AddonPartyList* partyList, int slot) =>
        (AddonPartyList.PartyListMemberStruct*)Unsafe.AsPointer(ref partyList->PartyMembers[0]) + slot;

    private static AtkResNode* NodeOf(AddonPartyList.PartyListMemberStruct* row) =>
        row->PartyMemberComponent == null ? null : (AtkResNode*)row->PartyMemberComponent->OwnerNode;
}
