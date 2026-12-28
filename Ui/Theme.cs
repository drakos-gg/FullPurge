using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;

namespace FullPurge.Ui;

/// <summary>Colors and sizes of Drakos's default theme, Woven fjords. Sizes are pixels at 100% scale.</summary>
internal static class Theme
{
    public const float Space8 = 8f;
    public const float Space12 = 12f;
    public const float Space16 = 16f;
    public const float Space24 = 24f;

    public const float CardCorner = 4f;
    public const float ControlCorner = 2f;
    public const float CloseButtonSize = 28f;

    public static readonly Vector4 Canvas = Hsl(220, 38, 5);
    public static readonly Vector4 Surface = Hsl(219, 34, 8);
    public static readonly Vector4 SurfaceRaised = Hsl(218, 30, 12);
    public static readonly Vector4 EdgeLight = Hsl(210, 40, 96, 0.06f);
    public static readonly Vector4 Text = Hsl(210, 28, 92);
    public static readonly Vector4 TextMuted = Hsl(212, 17, 71);
    public static readonly Vector4 TextSubtle = Hsl(213, 13, 58);
    public static readonly Vector4 Accent = Hsl(196, 68, 72);
    public static readonly Vector4 OnAccent = Hsl(220, 38, 5);
    public static readonly Vector4 Line = Hsl(217, 26, 16);
    public static readonly Vector4 LineStrong = Hsl(216, 20, 24);
    public static readonly Vector4 ControlBorder = Hsl(214, 12, 46);

    public static float Scaled(float px) => px * ImGuiHelpers.GlobalScale;

    /// <summary>Packs a color for a draw list at the current ImGui alpha, so disabled controls dim.</summary>
    public static uint Packed(Vector4 color) => ImGui.GetColorU32(color);

    private static Vector4 Hsl(float hueDegrees, float saturationPercent, float lightnessPercent, float alpha = 1f)
    {
        var saturation = saturationPercent / 100f;
        var lightness = lightnessPercent / 100f;
        var reach = saturation * MathF.Min(lightness, 1f - lightness);
        float Channel(float offset)
        {
            var k = (offset + hueDegrees / 30f) % 12f;
            return lightness - reach * Math.Clamp(MathF.Min(k - 3f, 9f - k), -1f, 1f);
        }

        return new Vector4(Channel(0f), Channel(8f), Channel(4f), alpha);
    }
}
