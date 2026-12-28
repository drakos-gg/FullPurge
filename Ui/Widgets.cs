using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace FullPurge.Ui;

/// <summary>Drakos's cards, switches and checkboxes.</summary>
internal sealed class Widgets(Fonts fonts)
{
    public const float SwitchWidth = 30f;

    private const float ColorChangeSeconds = 0.12f;
    private const float SwitchHeight = 16f;
    private const float SwitchKnob = 12f;
    private const float SwitchInset = 2f;
    private const float CheckboxSize = 14f;

    // How far each control's color change has run, from 0 to 1.
    private readonly Dictionary<uint, float> _progress = [];

    /// <summary>
    /// Draws <paramref name="content"/> on a card that is as tall as the content. Returns what the content returns: whether
    /// a setting changed.
    /// </summary>
    public static bool Card(Func<bool> content)
    {
        var padding = Theme.Scaled(Theme.Space12);
        var min = ImGui.GetCursorScreenPos();
        var width = ImGui.GetContentRegionAvail().X;
        var drawList = ImGui.GetWindowDrawList();

        // The card's height is known only after its content, so the content goes on a layer above the card.
        drawList.ChannelsSplit(2);
        drawList.ChannelsSetCurrent(1);
        ImGui.SetCursorScreenPos(min + new Vector2(padding));
        ImGui.BeginGroup();
        var changed = content();
        ImGui.EndGroup();

        var max = new Vector2(min.X + width, ImGui.GetItemRectMax().Y + padding);
        var corner = Theme.Scaled(Theme.CardCorner);
        drawList.ChannelsSetCurrent(0);
        drawList.AddRectFilled(min, max, Theme.Packed(Theme.Surface), corner);
        drawList.AddRectFilled(new Vector2(min.X + corner, min.Y), new Vector2(max.X - corner, min.Y + 1f), Theme.Packed(Theme.EdgeLight));
        drawList.ChannelsMerge();

        ImGui.SetCursorScreenPos(min);
        ImGui.Dummy(max - min);
        return changed;
    }

    /// <summary>
    /// The middle of the current font's capital letters, measured down from the top of a line of text. Centering on the
    /// letters looks right where the line box does not, because each font puts its letters elsewhere in it.
    /// </summary>
    public static unsafe float LetterMiddle()
    {
        var font = ImGui.GetFont();
        var letter = font.FindGlyph('H');
        return (letter->Y0 + letter->Y1) * 0.5f * ImGui.GetFontSize() / font.FontSize;
    }

    /// <summary>A card's title with the switch that turns the card's feature on, and a line saying what it does.</summary>
    public bool TitleSwitch(string title, string caption, ref bool value)
    {
        var min = ImGui.GetCursorScreenPos();
        var width = InnerWidth();
        var drawList = ImGui.GetWindowDrawList();

        float titleHeight;
        float titleMiddle;
        using (fonts.CardTitle.Push())
        {
            titleHeight = ImGui.GetTextLineHeight();
            titleMiddle = min.Y + LetterMiddle();
            drawList.AddText(min, Theme.Packed(Theme.Text), title);
        }

        var changed = Switch($"##{title}", min.X + width, titleMiddle, ref value);

        ImGui.SetCursorScreenPos(new Vector2(min.X, min.Y + titleHeight + Theme.Scaled(2f)));
        CaptionText(caption, width);
        return changed;
    }

    /// <summary>A switch that ends at <paramref name="right"/> and is centered on <paramref name="middle"/>.</summary>
    public bool Switch(string id, float right, float middle, ref bool value)
    {
        var size = new Vector2(Theme.Scaled(SwitchWidth), Theme.Scaled(SwitchHeight));
        var min = new Vector2(right - size.X, MathF.Round(middle - size.Y * 0.5f));
        ImGui.SetCursorScreenPos(min);
        var changed = ImGui.InvisibleButton(id, size);
        if (changed)
            value = !value;

        var on = Ease(ImGui.GetID(id), value);
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddRectFilled(min, min + size, Theme.Packed(Vector4.Lerp(Theme.LineStrong, Theme.Accent, on)), Theme.Scaled(Theme.ControlCorner));

        var inset = Theme.Scaled(SwitchInset);
        var knob = Theme.Scaled(SwitchKnob);
        var knobMin = min + new Vector2(inset + (size.X - knob - inset * 2f) * on, inset);
        drawList.AddRectFilled(knobMin, knobMin + new Vector2(knob), Theme.Packed(Vector4.Lerp(Theme.TextMuted, Theme.OnAccent, on)), Theme.Scaled(1f));
        return changed;
    }

    public bool Checkbox(string label, ref bool value)
    {
        using var font = fonts.Control.Push();
        var min = ImGui.GetCursorScreenPos();
        var box = Theme.Scaled(CheckboxSize);
        var gap = Theme.Scaled(Theme.Space8);
        var labelSize = ImGui.CalcTextSize(label);
        var height = MathF.Max(box, labelSize.Y);
        var changed = ImGui.InvisibleButton(label, new Vector2(box + gap + labelSize.X, height));
        if (changed)
            value = !value;

        var drawList = ImGui.GetWindowDrawList();
        var boxMin = new Vector2(min.X, min.Y + (height - box) * 0.5f);
        var boxMax = boxMin + new Vector2(box);
        var corner = Theme.Scaled(Theme.ControlCorner);
        drawList.AddRectFilled(boxMin, boxMax, Theme.Packed(value ? Theme.Accent : Theme.Canvas), corner);
        drawList.AddRect(boxMin, boxMax, Theme.Packed(value ? Theme.Accent : Theme.ControlBorder), corner);
        if (value)
        {
            drawList.PathLineTo(boxMin + new Vector2(0.24f, 0.52f) * box);
            drawList.PathLineTo(boxMin + new Vector2(0.43f, 0.71f) * box);
            drawList.PathLineTo(boxMin + new Vector2(0.77f, 0.31f) * box);
            drawList.PathStroke(Theme.Packed(Theme.OnAccent), ImDrawFlags.None, Theme.Scaled(1.6f));
        }

        drawList.AddText(new Vector2(boxMax.X + gap, min.Y + (height - labelSize.Y) * 0.5f), Theme.Packed(Theme.Text), label);
        return changed;
    }

    public bool CloseButton()
    {
        const string id = "##close";
        var size = new Vector2(Theme.Scaled(Theme.CloseButtonSize));
        var min = ImGui.GetCursorScreenPos();
        var pressed = ImGui.InvisibleButton(id, size);
        var hover = Ease(ImGui.GetID(id), ImGui.IsItemHovered());

        var drawList = ImGui.GetWindowDrawList();
        drawList.AddRectFilled(min, min + size, Theme.Packed(Theme.SurfaceRaised with { W = hover }), Theme.Scaled(Theme.ControlCorner));
        var center = min + size * 0.5f;
        var arm = Theme.Scaled(4.5f);
        var color = Theme.Packed(Vector4.Lerp(Theme.TextMuted, Theme.Text, hover));
        drawList.AddLine(center - new Vector2(arm), center + new Vector2(arm), color, Theme.Scaled(1.4f));
        drawList.AddLine(center + new Vector2(-arm, arm), center + new Vector2(arm, -arm), color, Theme.Scaled(1.4f));
        return pressed;
    }

    public void CaptionText(string text, float width)
    {
        using var font = fonts.Caption.Push();
        ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
        ImGui.PushStyleColor(ImGuiCol.Text, Theme.TextSubtle);
        ImGui.TextUnformatted(text);
        ImGui.PopStyleColor();
        ImGui.PopTextWrapPos();
    }

    // Content starts one card padding in from the left. This keeps the same room on the right.
    private static float InnerWidth() => ImGui.GetContentRegionAvail().X - Theme.Scaled(Theme.Space12);

    // Moves a control's color change toward on or off. A control seen for the first time starts settled.
    private float Ease(uint id, bool on)
    {
        var target = on ? 1f : 0f;
        var current = _progress.GetValueOrDefault(id, target);
        var step = ImGui.GetIO().DeltaTime / ColorChangeSeconds;
        return _progress[id] = current < target ? MathF.Min(current + step, target) : MathF.Max(current - step, target);
    }
}
