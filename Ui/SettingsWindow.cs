using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;

namespace FullPurge.Ui;

internal sealed class SettingsWindow : Window
{
    private const float WidthPx = 460f;
    private const float HeaderHeightPx = 56f;

    private readonly Configuration _config;
    private readonly PurgeState _state;
    private readonly Fonts _fonts;
    private readonly Widgets _widgets;
    private readonly Action _onSettingsChanged;
    private readonly Action<bool> _setOn;

    /// <param name="onSettingsChanged">Saves the settings and applies them.</param>
    /// <param name="setOn">Turns the whole plugin on, or off for now.</param>
    public SettingsWindow(Configuration config, PurgeState state, Fonts fonts, Action onSettingsChanged, Action<bool> setOn)
        : base("FullPurge###FullPurgeSettings", ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.AlwaysAutoResize)
    {
        _config = config;
        _state = state;
        _fonts = fonts;
        _widgets = new Widgets(fonts);
        _onSettingsChanged = onSettingsChanged;
        _setOn = setOn;
        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(WidthPx, 0f),
            MaximumSize = new Vector2(WidthPx, float.MaxValue),
        };
    }

    public override void PreDraw()
    {
        ImGui.PushStyleVar(ImGuiStyleVar.WindowRounding, 0f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 1f);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(Theme.Scaled(Theme.Space16)));
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(Theme.Scaled(Theme.Space8)));
        ImGui.PushStyleVar(ImGuiStyleVar.DisabledAlpha, 0.4f);
        ImGui.PushStyleColor(ImGuiCol.WindowBg, Theme.Canvas);
        ImGui.PushStyleColor(ImGuiCol.Border, Theme.LineStrong);
    }

    public override void PostDraw()
    {
        ImGui.PopStyleColor(2);
        ImGui.PopStyleVar(5);
    }

    public override void Draw()
    {
        DrawHeader();

        // The settings stay readable while the plugin is off, but only turning it on again has an effect.
        ImGui.BeginDisabled(!_state.IsOn);
        var changed = DrawHidingCard("Chat", "Removes messages from blacklisted players", _config.Chat);
        changed |= DrawHidingCard("Party list", "Removes blacklisted players from the party list", _config.PartyList);
        changed |= DrawCrystallineConflictCard();
        changed |= DrawHidingCard("Characters", "Hides blacklisted player models and pets", _config.Characters);
        ImGui.EndDisabled();

        if (changed)
            _onSettingsChanged();
    }

    private void DrawHeader()
    {
        var min = ImGui.GetWindowPos() + Vector2.One;
        var max = new Vector2(min.X + ImGui.GetWindowWidth() - 2f, min.Y + Theme.Scaled(HeaderHeightPx));
        var middle = (min.Y + max.Y) * 0.5f;
        var left = min.X + Theme.Scaled(Theme.Space16);
        var drawList = ImGui.GetWindowDrawList();
        drawList.PushClipRectFullScreen();
        drawList.AddRectFilled(min, max, Theme.Packed(Theme.Surface));
        drawList.AddRectFilled(new Vector2(min.X, max.Y - 1f), max, Theme.Packed(Theme.Line));
        drawList.PopClipRect();

        const string title = "FullPurge";
        float titleRight;
        using (_fonts.PageTitle.Push())
        {
            drawList.AddText(new Vector2(left, MathF.Round(middle - Widgets.LetterMiddle())), Theme.Packed(Theme.Text), title);
            titleRight = left + ImGui.CalcTextSize(title).X;
        }

        var isOn = _state.IsOn;
        if (_widgets.Switch("##on", titleRight + Theme.Scaled(Theme.Space12 + Widgets.SwitchWidth), middle, ref isOn))
            _setOn(isOn);

        var closeX = max.X - Theme.Scaled(Theme.Space12 + Theme.CloseButtonSize);
        ImGui.SetCursorScreenPos(new Vector2(closeX, middle - Theme.Scaled(Theme.CloseButtonSize) * 0.5f));
        if (_widgets.CloseButton())
            IsOpen = false;

        ImGui.SetCursorScreenPos(new Vector2(ImGui.GetWindowPos().X + Theme.Scaled(Theme.Space16), max.Y + Theme.Scaled(Theme.Space16)));
    }

    private bool DrawCrystallineConflictCard() => Widgets.Card(() => _widgets.TitleSwitch(
        "Crystalline Conflict teams", "Removes blacklisted players from party lists in Crystalline Conflict", ref _config.HideCrystallineConflictRows));

    private bool DrawHidingCard(string title, string caption, HidingOption option) => Widgets.Card(() =>
    {
        ImGui.PushID(title);
        var changed = _widgets.TitleSwitch(title, caption, ref option.Enabled);
        if (option.Enabled)
        {
            changed |= _widgets.Checkbox("Also in PvE duties", ref option.InDuties);
            ImGui.SameLine(0f, Theme.Scaled(Theme.Space24));
            changed |= _widgets.Checkbox("Also in PvP", ref option.InPvp);
        }

        ImGui.PopID();
        return changed;
    });
}
