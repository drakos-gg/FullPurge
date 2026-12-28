using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Character;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace FullPurge.Hiding;

/// <summary>
/// Hides blacklisted players with their nameplate, pet, chocobo, minion and following mount, using the same render flags
/// as <c>/pvis</c>.
/// </summary>
internal sealed unsafe class CharacterHider : IDisposable
{
    private const VisibilityFlags Invisible = VisibilityFlags.Model | VisibilityFlags.Nameplate;

    // Players and what they own sit in the first 200 object slots. Slot 0 is the local player.
    private const int FirstSlot = 1;
    private const int SlotCount = 200;

    private readonly PurgeState _state;
    private readonly IFramework _framework;
    private readonly IClientState _clientState;
    private readonly ICondition _condition;
    private readonly HashSet<ulong> _hidden = [];

    public CharacterHider(PurgeState state, IFramework framework, IClientState clientState, ICondition condition)
    {
        _state = state;
        _framework = framework;
        _clientState = clientState;
        _condition = condition;
        _framework.Update += OnUpdate;
        _clientState.TerritoryChanged += OnTerritoryChanged;
    }

    public void Dispose()
    {
        _framework.Update -= OnUpdate;
        _clientState.TerritoryChanged -= OnTerritoryChanged;
        UpdateCharacters(hide: false);
    }

    // A new zone has new objects, so nothing hidden in the last one is left to show again.
    private void OnTerritoryChanged(uint territory) => _hidden.Clear();

    private void OnUpdate(IFramework framework)
    {
        if (!_condition[ConditionFlag.BetweenAreas])
            UpdateCharacters(_state.HidesCharacters);
    }

    private void UpdateCharacters(bool hide)
    {
        if (!hide && _hidden.Count == 0)
            return;

        var objects = GameObjectManager.Instance()->Objects.IndexSorted;
        for (var slot = FirstSlot; slot < SlotCount; slot++)
        {
            var gameObject = objects[slot].Value;
            if (gameObject == null || !gameObject->IsCharacter())
                continue;

            var id = (ulong)gameObject->GetGameObjectId();
            if (hide && Blacklist.Contains(PlayerBehind((Character*)gameObject)))
            {
                gameObject->RenderFlags |= Invisible;
                _hidden.Add(id);
            }
            else if (_hidden.Remove(id))
            {
                gameObject->RenderFlags &= ~Invisible;
            }
        }
    }

    // The player this character is or belongs to, or null for an NPC.
    private static Character* PlayerBehind(Character* character) => character->ObjectKind switch
    {
        ObjectKind.Pc => character,
        ObjectKind.BattleNpc when (BattleNpcSubKind)character->SubKind is BattleNpcSubKind.Pet or BattleNpcSubKind.Buddy =>
            PlayerWithEntityId(character->OwnerId),
        ObjectKind.Companion or ObjectKind.FollowMount => PlayerWithEntityId(character->CompanionOwnerId),
        _ => null,
    };

    private static Character* PlayerWithEntityId(uint entityId) =>
        (Character*)CharacterManager.Instance()->LookupBattleCharaByEntityId(entityId);
}
