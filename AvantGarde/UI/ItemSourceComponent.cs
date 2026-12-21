using System.Collections.Generic;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility.Raii;

using AvantGarde.Managers;
using AvantGarde.Utilities;

namespace AvantGarde.UI;

// TODO: Config-based filter for Calamity Salvagers / Recompense Officers?
//       Config-based filter for undesired source types
public class ItemSourceComponent
{
    public static void DrawUnknown()
    {
        if (ImGuiUtils.GameIcon(SourceIcons.SourceTypeIconQuestionMark))
                ImGui.SameLine();

        ImGui.Text("Unknown Source!\nWork In Progress...");
    }

    public static void Draw(List<PlainItemSource> sources)
    {
        for (var i = 0; i < sources.Count; i++)
        {
            Draw(sources[i], i);
        }
    }

    public static void Draw(PlainItemSource source, int index)
    {
        if (ImGui.Selectable($"##avantgarde-source-select-{index}", false, ImGuiSelectableFlags.None, new(ImGui.GetContentRegionAvail().X, ImGuiUtils.IconSize.Y)))
        {
            source.OnClick();
        }
        ImGui.SetCursorPosY(ImGui.GetCursorPosY() - ImGuiUtils.IconSize.Y - ImGui.GetStyle().FramePadding.Y);

        if (source.Icon is < 061750 or >= 061900) // Include currency items without backgrounds?
        {
            if (ImGuiUtils.FramedGameIcon(source.Icon))
            {
                ImGui.SetCursorPosX(ImGuiUtils.IconSize.X + (ImGui.GetStyle().FramePadding.X * 2f) + ImGui.GetStyle().ItemSpacing.X);
            }
        }
        else
        {
            if (ImGuiUtils.GameIcon(source.Icon))
            {
                ImGui.SameLine();
            }
        }

        ImGui.Text(source.GetInfo());

        if (ImGui.IsItemHovered())
        {
            var tooltipText = source.GetTooltip();
            if (tooltipText is not null)
            {
                using var tooltip = ImRaii.Tooltip();
                ImGui.TextColored(ImGuiUtils.TextColor70, tooltipText);
            }

            if (source is IHyperlinkHoverable hyperlinkSource)
            {
                hyperlinkSource.AddUrlTooltip();
            }
        }
    }
}
