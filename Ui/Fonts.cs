using System;
using System.IO;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Plugin;

namespace FullPurge.Ui;

/// <summary>The text styles Drakos uses. The font files ship next to the plugin.</summary>
internal sealed class Fonts : IDisposable
{
    // ImGui fits a font's whole line box into the requested size, which draws text smaller than its design size. These are
    // each font's line box height over its design size.
    private const float BarlowLineBox = 1.2f;
    private const float SpaceGroteskLineBox = 1.276f;

    public Fonts(IDalamudPluginInterface pluginInterface)
    {
        var folder = Path.Combine(pluginInterface.AssemblyLocation.DirectoryName!, "Assets", "Fonts");
        IFontHandle Load(string fileName, float sizePx)
        {
            var path = Path.Combine(folder, fileName);
            return pluginInterface.UiBuilder.FontAtlas.NewDelegateFontHandle(
                build => build.OnPreBuild(toolkit => toolkit.AddFontFromFile(path, new SafeFontConfig { SizePx = sizePx })));
        }

        PageTitle = Load("BarlowCondensed-SemiBold.ttf", 26f * BarlowLineBox);
        CardTitle = Load("BarlowCondensed-SemiBold.ttf", 18f * BarlowLineBox);
        Control = Load("SpaceGrotesk-Medium.ttf", 13f * SpaceGroteskLineBox);
        Caption = Load("SpaceGrotesk-Regular.ttf", 12f * SpaceGroteskLineBox);
    }

    public IFontHandle PageTitle { get; }

    public IFontHandle CardTitle { get; }

    public IFontHandle Control { get; }

    public IFontHandle Caption { get; }

    public void Dispose()
    {
        PageTitle.Dispose();
        CardTitle.Dispose();
        Control.Dispose();
        Caption.Dispose();
    }
}
