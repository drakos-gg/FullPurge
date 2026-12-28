using System;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace FullPurge.Hiding;

/// <summary>
/// Hides rows of one game window. The game lays its rows out again on every update, so this undoes its own changes
/// before each update and applies them again after it.
/// </summary>
internal abstract unsafe class WindowRowHider : IDisposable
{
    private readonly string _windowName;
    private readonly IAddonLifecycle _lifecycle;
    private readonly IGameGui _gameGui;
    private readonly NodeEdits _edits = new();

    protected WindowRowHider(string windowName, IAddonLifecycle lifecycle, IGameGui gameGui)
    {
        _windowName = windowName;
        _lifecycle = lifecycle;
        _gameGui = gameGui;
        _lifecycle.RegisterListener(AddonEvent.PreRequestedUpdate, windowName, BeforeUpdate);
        _lifecycle.RegisterListener(AddonEvent.PostRequestedUpdate, windowName, AfterUpdate);
        _lifecycle.RegisterListener(AddonEvent.PreFinalize, windowName, BeforeClose);
    }

    /// <summary>Applies the current settings now instead of at the game's next update.</summary>
    public void Refresh()
    {
        _edits.UndoAll();
        var window = (AtkUnitBase*)_gameGui.GetAddonByName(_windowName).Address;
        if (window != null && window->IsReady)
            HideRows(window, _edits);
    }

    public void Dispose()
    {
        _lifecycle.UnregisterListener(BeforeUpdate, AfterUpdate, BeforeClose);
        _edits.UndoAll();
    }

    protected abstract void HideRows(AtkUnitBase* window, NodeEdits edits);

    private void BeforeUpdate(AddonEvent type, AddonArgs args) => _edits.UndoAll();

    private void AfterUpdate(AddonEvent type, AddonArgs args) => HideRows((AtkUnitBase*)args.Addon.Address, _edits);

    private void BeforeClose(AddonEvent type, AddonArgs args) => _edits.Forget();
}
