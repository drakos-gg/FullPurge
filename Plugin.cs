using System;
using System.Linq;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using FullPurge.Hiding;
using FullPurge.Ui;

namespace FullPurge;

public sealed class Plugin : IDalamudPlugin
{
    private const string Command = "/fullpurge";

    private readonly IDalamudPluginInterface _pluginInterface;
    private readonly ICommandManager _commands;
    private readonly IChatGui _chat;
    private readonly Configuration _config;
    private readonly PurgeState _state;
    private readonly ChatFilter _chatFilter;
    private readonly CharacterHider _characterHider;
    private readonly WindowRowHider[] _rowHiders;
    private readonly Fonts _fonts;
    private readonly WindowSystem _windows = new("FullPurge");
    private readonly SettingsWindow _settingsWindow;

    public Plugin(
        IDalamudPluginInterface pluginInterface,
        ICommandManager commands,
        IChatGui chat,
        IClientState clientState,
        IDutyState dutyState,
        ICondition condition,
        IFramework framework,
        IAddonLifecycle lifecycle,
        IGameGui gameGui,
        ISeStringEvaluator evaluator)
    {
        _pluginInterface = pluginInterface;
        _commands = commands;
        _chat = chat;
        _config = pluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        _state = new PurgeState(_config, clientState, dutyState);

        _fonts = new Fonts(pluginInterface);
        _settingsWindow = new SettingsWindow(_config, _state, _fonts, SaveAndApplySettings, SetOn);
        _windows.AddWindow(_settingsWindow);

        _chatFilter = new ChatFilter(_state, chat, clientState, evaluator);
        _characterHider = new CharacterHider(_state, framework, clientState, condition);
        _rowHiders =
        [
            new PartyListHider(_state, lifecycle, gameGui),
            .. CrystallineConflictHider.WindowNames.Select(name => new CrystallineConflictHider(name, _state, lifecycle, gameGui)),
        ];

        _pluginInterface.UiBuilder.Draw += _windows.Draw;
        _pluginInterface.UiBuilder.OpenMainUi += _settingsWindow.Toggle;
        _pluginInterface.UiBuilder.OpenConfigUi += _settingsWindow.Toggle;
        _commands.AddHandler(Command, new CommandInfo(OnCommand)
        {
            HelpMessage = "Open the settings. \"/fullpurge off\" turns everything off for now and \"/fullpurge on\" turns it back on.",
        });
    }

    public void Dispose()
    {
        _commands.RemoveHandler(Command);
        _pluginInterface.UiBuilder.OpenConfigUi -= _settingsWindow.Toggle;
        _pluginInterface.UiBuilder.OpenMainUi -= _settingsWindow.Toggle;
        _pluginInterface.UiBuilder.Draw -= _windows.Draw;

        foreach (var rowHider in _rowHiders)
            rowHider.Dispose();
        _characterHider.Dispose();
        _chatFilter.Dispose();
        _windows.RemoveAllWindows();
        _fonts.Dispose();
    }

    private void OnCommand(string command, string arguments)
    {
        var argument = arguments.Trim();
        if (argument.Equals("off", StringComparison.OrdinalIgnoreCase))
        {
            SetOn(false);
            _chat.Print("Off for now. Use /fullpurge on to turn it back on.", "FullPurge");
        }
        else if (argument.Equals("on", StringComparison.OrdinalIgnoreCase))
        {
            SetOn(true);
            _chat.Print("On.", "FullPurge");
        }
        else
        {
            _settingsWindow.Toggle();
        }
    }

    private void SetOn(bool on)
    {
        _state.IsOn = on;
        RefreshRows();
    }

    private void SaveAndApplySettings()
    {
        _pluginInterface.SavePluginConfig(_config);
        RefreshRows();
    }

    private void RefreshRows()
    {
        foreach (var rowHider in _rowHiders)
            rowHider.Refresh();
    }
}
