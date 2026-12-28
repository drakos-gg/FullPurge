using System;
using System.Buffers;
using System.Linq;
using Dalamud.Game.Chat;
using Dalamud.Game.Text;
using Dalamud.Game.Text.Evaluator;
using Dalamud.Plugin.Services;

namespace FullPurge.Hiding;

/// <summary>
/// Drops chat lines from blacklisted players. The game has already replaced their name with "Unknown 01" and their
/// message with "(This message is from a blacklisted character.)", so this looks for those texts in the game's language.
/// </summary>
internal sealed class ChatFilter : IDisposable
{
    private const uint HiddenMessageAddonRow = 14828;
    private const uint HiddenNameAddonRow = 14831;

    // The game numbers up to 23 blacklisted players at a time, from 1. Anyone else it hides is just "Unknown".
    private const int HighestNumber = 23;
    private const int NoNumber = 0;

    private readonly PurgeState _state;
    private readonly IChatGui _chat;
    private readonly Lazy<string> _hiddenMessage;
    private readonly Lazy<string> _unnumberedName;
    private readonly Lazy<SearchValues<string>> _numberedNames;

    public ChatFilter(PurgeState state, IChatGui chat, IClientState clientState, ISeStringEvaluator evaluator)
    {
        _state = state;
        _chat = chat;
        _hiddenMessage = new(() => GameText(HiddenMessageAddonRow));
        _unnumberedName = new(() => GameText(HiddenNameAddonRow, NoNumber).Trim());
        _numberedNames = new(() => SearchValues.Create(
            [.. Enumerable.Range(1, HighestNumber).Select(number => GameText(HiddenNameAddonRow, number))],
            StringComparison.Ordinal));
        _chat.ChatMessage += OnChatMessage;

        string GameText(uint addonRow, int number = NoNumber)
        {
            SeStringParameter[] parameters = [(uint)number];
            return evaluator.EvaluateFromAddon(addonRow, parameters, clientState.ClientLanguage).ExtractText();
        }
    }

    public void Dispose() => _chat.ChatMessage -= OnChatMessage;

    private void OnChatMessage(IHandleableChatMessage line)
    {
        if (_state.FiltersChat && !line.IsHandled && IsAboutBlacklistedPlayer(line))
            line.PreventOriginal();
    }

    private bool IsAboutBlacklistedPlayer(IHandleableChatMessage line)
    {
        var sender = line.OriginalSender.ExtractText();
        var message = line.OriginalMessage.ExtractText();
        if (message == _hiddenMessage.Value
            || sender.Trim() == _unnumberedName.Value
            || sender.AsSpan().ContainsAny(_numberedNames.Value))
            return true;

        // Battle, system and emote lines name the player in the text. Player chat is left alone, so a friend can still
        // type "Unknown 01".
        var isWrittenByGame = sender.Length == 0 || line.LogKind == XivChatType.StandardEmote;
        return isWrittenByGame && message.AsSpan().ContainsAny(_numberedNames.Value);
    }
}
