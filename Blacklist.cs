using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Group;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using static FFXIVClientStructs.FFXIV.Client.UI.Info.InfoProxyBlacklist;

namespace FullPurge;

/// <summary>Asks the game whether a player is on the blacklist.</summary>
internal static unsafe class Blacklist
{
    private const uint NoEntityId = 0xE0000000;

    public static bool Contains(Character* character) =>
        character != null && Contains(character->AccountId, character->ContentId);

    public static bool ContainsEntity(uint entityId)
    {
        if (entityId is 0 or NoEntityId)
            return false;

        var character = CharacterManager.Instance()->LookupBattleCharaByEntityId(entityId);
        if (character != null)
            return Contains((Character*)character);

        var member = GroupManager.Instance()->GetGroup()->GetPartyMemberByEntityId(entityId);
        return member != null && Contains(member->AccountId, member->ContentId);
    }

    public static bool ContainsPartyMember(ulong contentId)
    {
        if (contentId == 0)
            return false;

        var member = GroupManager.Instance()->GetGroup()->GetPartyMemberByContentId(contentId);
        if (member != null)
            return Contains(member->AccountId, contentId);

        var crossWorldMember = InfoProxyCrossRealm.GetMemberByContentId(contentId);
        return crossWorldMember != null && Contains(AccountIdOf(crossWorldMember), contentId);
    }

    // The game answers 0 until it has loaded the blacklist, so only the two "blocked" answers count.
    private static bool Contains(ulong accountId, ulong contentId)
    {
        var blacklist = InfoProxyBlacklist.Instance();
        return blacklist != null
            && blacklist->GetBlockResultType(accountId, contentId) is BlockResultType.BlockedByAccountId or BlockResultType.BlockedByContentId;
    }

    // FFXIVClientStructs does not name this field. The game reads the account ID here for its own blacklist check.
    private static ulong AccountIdOf(CrossRealmMember* member) => *(ulong*)((byte*)member + 0x8);
}
