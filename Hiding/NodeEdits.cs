using System;
using System.Collections.Generic;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace FullPurge.Hiding;

/// <summary>Changes nodes of one game window and remembers how to undo every change.</summary>
internal sealed unsafe class NodeEdits
{
    private readonly List<Action> _undo = [];

    public void Hide(AtkResNode* node)
    {
        if (!node->IsVisible())
            return;

        _undo.Add(() => node->ToggleVisibility(true));
        node->ToggleVisibility(false);
    }

    public void MoveUp(AtkResNode* node, float distance)
    {
        var y = node->Y;
        _undo.Add(() => node->SetYFloat(y));
        node->SetYFloat(y - distance);
    }

    public void Shorten(AtkResNode* node, int distance)
    {
        var height = node->Height;
        _undo.Add(() => node->SetHeight(height));
        node->SetHeight((ushort)int.Max(0, height - distance));
    }

    public void UndoAll()
    {
        foreach (var undo in _undo)
            undo();
        _undo.Clear();
    }

    /// <summary>Drops the remembered nodes without touching them, because the game is about to free them.</summary>
    public void Forget() => _undo.Clear();
}
