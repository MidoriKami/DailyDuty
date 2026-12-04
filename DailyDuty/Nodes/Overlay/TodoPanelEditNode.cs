using System;
using DailyDuty.Features;
using DailyDuty.Interfaces;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Layout;
using KamiToolKit.UI;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Nodes.Layout;

namespace DailyDuty.Nodes.Overlay;

public class TodoPanelEditNode : ResNode, ILayoutFiller {

    public LayoutFill LayoutFill { get; set; } = LayoutFill.Both;

    public Action? OnPanelNameChanged { get; init; }

    private readonly ILayoutNode layoutContainer;

    private TodoPanelConfig? panelConfig;
    private TodoOverlayConfig? overlayConfig;

    // Module Selection Tab
    private ListNode<IModule, TodoListItemNode>? moduleListNode;

    // Panel Info Section
    private TextInputNode? displayLabelNode;

    // Appearance Section
    private ColorEditNode? textColorNode;
    private ColorEditNode? outlineColorNode;
    private FloatSliderNode? backgroundAlphaNode;
    private FloatSliderNode? buttonAlphaNode;

    // Layout Section
    private FloatSliderNode? scaleNode;
    private SliderNode? widthNode;
    private SliderNode? listOffsetNode;
    private SliderNode? itemSpacingNode;
    private DropDownNode<VerticalListAlignment>? alignmentNode;
    private CheckboxNode? showFrameNode;

    // Interaction Section
    private CheckboxNode? enableMovingNode;
    private CheckboxNode? autoHideNode;
    private CheckboxNode? collapsedNode;
    private CheckboxNode? questListPinNode;

    public TodoPanelEditNode() {
        layoutContainer = NativeUiBuilder.Create(builder => builder
            .TabbedContent(tabBuilder => tabBuilder
                .AddTab(Strings.TodoOverlay_Modules, BuildModuleSelectTab)
                .AddTab(Strings.TodoOverlay_Style, BuildPanelEditTab)
           ));

        layoutContainer.AttachNode(this);
    }

    protected override void OnSizeChanged() {
        base.OnSizeChanged();

        layoutContainer.Size = Size;
    }

    private void BuildModuleSelectTab(NodeBuilder builder) => builder
        .Spacer(5.0f)
        .List<IModule, TodoListItemNode>(
            [.. System.Controller.Modules],
            OnModuleSelected,
            out moduleListNode);

    private void BuildPanelEditTab(NodeBuilder builder) => builder
        .Spacer(10.0f)
        .VerticalList(options => options
            .Scrolling(BuildStyleSections, scrollingNode => {
                scrollingNode.LayoutFill = LayoutFill.Both;
                scrollingNode.AutoHideScrollBar = true;
            }));

    private void BuildStyleSections(NodeBuilder builder) => builder
        .Spacer(5.0f)
        .BuildAction(BuildPanelInfoSection)
        .Spacer(6.0f)
        .Separator()
        .Spacer(6.0f)
        .BuildAction(BuildAppearanceSection)
        .Spacer(6.0f)
        .Separator()
        .Spacer(6.0f)
        .BuildAction(BuildLayoutSection)
        .Spacer(6.0f)
        .Separator()
        .Spacer(6.0f)
        .BuildAction(BuildInteractionSection).Build();

    private void BuildPanelInfoSection(NodeBuilder builder) => builder
        .CategoryLabel(Strings.TodoOverlay_PanelInfo)
        .Spacer(2.0f)
        .Row(Strings.TodoOverlay_DisplayLabel, right => right
            .InputText(newValue => {
                panelConfig?.Label = newValue.IsEmpty ? Strings.TodoOverlay_NewPanel : newValue.ToString();
                panelConfig?.IsDirty = true;
                overlayConfig?.Save();
                OnPanelNameChanged?.Invoke();
            },
                out displayLabelNode,
            panelConfig?.Label ?? string.Empty));

    private void BuildAppearanceSection(NodeBuilder builder) => builder
        .CategoryLabel(Strings.TodoOverlay_Appearance)
        .Spacer(2.0f)
        .Row(Strings.TodoOverlay_TextColor, right => right
            .ColorEdit4(panelConfig?.TextColor ?? ColorHelper.GetColor(1), ColorHelper.GetColor(1), newTextColor => {
                panelConfig?.TextColor = newTextColor;
                panelConfig?.IsDirty = true;
                overlayConfig?.Save();
            }, out textColorNode))
        .Row(Strings.TodoOverlay_OutlineColor, right => right
            .ColorEdit4(panelConfig?.OutlineColor ?? ColorHelper.GetColor(53), ColorHelper.GetColor(53), newOutlineColor => {
                panelConfig?.OutlineColor = newOutlineColor;
                panelConfig?.IsDirty = true;
                overlayConfig?.Save();
            }, out outlineColorNode))
        .Row(Strings.TodoOverlay_BackgroundAlpha, right => right
            .FloatSlider(panelConfig?.Alpha ?? 1.0f, 0.0f, 1.0f, newAlpha => {
                panelConfig?.Alpha = newAlpha;
                panelConfig?.IsDirty = true;
                overlayConfig?.Save();
            }, out backgroundAlphaNode))
        .Row(Strings.TodoOverlay_ButtonAlpha, right => right
            .FloatSlider(panelConfig?.ButtonAlpha ?? 1.0f, 0.1f, 1.0f, newButtonAlpha => {
                panelConfig?.ButtonAlpha = newButtonAlpha;
                panelConfig?.IsDirty = true;
                overlayConfig?.Save();
            }, out buttonAlphaNode));

    private void BuildLayoutSection(NodeBuilder builder) => builder
        .CategoryLabel(Strings.TodoOverlay_Layout)
        .Spacer(2.0f)
        .Row(Strings.TodoOverlay_Scale, right => right
            .FloatSlider(panelConfig?.Scale ?? 1.0f, 0.5f, 2.0f, newScale => {
                panelConfig?.Scale = newScale;
                panelConfig?.IsDirty = true;
                overlayConfig?.Save();
            }, out scaleNode))
        .Row(Strings.TodoOverlay_Width, right => right
            .IntSlider(panelConfig?.Width ?? 225, 150, 400, newWidth => {
                panelConfig?.Width = newWidth;
                panelConfig?.IsDirty = true;
                overlayConfig?.Save();
            }, out widthNode))
        .Row(Strings.TodoOverlay_ListXOffset, right => right
            .IntSlider(panelConfig?.ListXOffset ?? 18, 0, 100, newListXOffset => {
                panelConfig?.ListXOffset = newListXOffset;
                panelConfig?.IsDirty = true;
                overlayConfig?.Save();
            }, out listOffsetNode))
        .Row(Strings.TodoOverlay_ItemSpacing, right => right
            .IntSlider(panelConfig?.ItemSpacing ?? 0, -6, 20, newSpacing => {
                panelConfig?.ItemSpacing = newSpacing;
                panelConfig?.IsDirty = true;
                overlayConfig?.Save();
            }, out itemSpacingNode))
        .Row(Strings.TodoOverlay_Alignment, right => right
            .Combo([VerticalListAlignment.Left, VerticalListAlignment.Right], panelConfig?.Alignment ?? VerticalListAlignment.Left, newAlignment => {
                panelConfig?.Alignment = newAlignment;
                panelConfig?.IsDirty = true;
                overlayConfig?.Save();
            },
            alignment => alignment == VerticalListAlignment.Left ? Strings.TodoOverlay_Left : Strings.TodoOverlay_Right,
            out alignmentNode))
        .Checkbox(Strings.TodoOverlay_ShowFrame, panelConfig?.ShowFrame ?? true, newValue => {
            panelConfig?.ShowFrame = newValue;
            panelConfig?.IsDirty = true;
            overlayConfig?.Save();
        }, out showFrameNode);


    private void BuildInteractionSection(NodeBuilder builder) => builder
        .CategoryLabel(Strings.TodoOverlay_Interaction)
        .Spacer(2.0f)
        .Checkbox(Strings.TodoOverlay_EnableMoving, panelConfig?.EnableMoving ?? false, newValue => {
            panelConfig?.EnableMoving = newValue;
            panelConfig?.IsDirty = true;
        }, out enableMovingNode)
        .Checkbox(Strings.TodoOverlay_AutoHideWhenComplete, panelConfig?.AutoHideWhenEmpty ?? false, newValue => {
            panelConfig?.AutoHideWhenEmpty = newValue;
            panelConfig?.IsDirty = true;
            overlayConfig?.Save();
        }, out autoHideNode)
        .Checkbox(Strings.TodoOverlay_Collapsed, panelConfig?.Collapsed ?? false, newValue => {
            panelConfig?.Collapsed = newValue;
            panelConfig?.IsDirty = true;
            overlayConfig?.Save();
        }, out collapsedNode)
        .Spacer(2.0f)
        .Checkbox(Strings.TodoOverlay_PinToQuestList, panelConfig?.AttachToQuestList ?? false, newValue => {
            panelConfig?.AttachToQuestList = newValue;
            panelConfig?.IsDirty = true;
            overlayConfig?.Save();
        }, out questListPinNode, configure => configure.TextTooltip = Strings.TodoOverlay_PinToQuestListTooltip)
        .Spacer(6.0f);

    private void OnModuleSelected(TodoListItemNode todoOptionNode, IModule selectedModule) {
        if (panelConfig is null) return;

        if (todoOptionNode.IsChecked) {
            panelConfig.Modules.Add(selectedModule.DisplayName);
        }
        else {
            panelConfig.Modules.Remove(selectedModule.DisplayName);
        }

        panelConfig.IsDirty = true;
        overlayConfig?.Save();
    }

    public void LoadPanelData(TodoPanelConfig todoPanelConfig, TodoOverlayConfig todoOverlayConfig) {
        panelConfig = todoPanelConfig;
        overlayConfig = todoOverlayConfig;

        // Module Selection Tab
        moduleListNode?.NodeReferenceData = panelConfig;
        moduleListNode?.Update();

        // Panel Info Section
        displayLabelNode?.SetValueSilent(panelConfig.Label);

        // Appearance Section
        textColorNode?.CurrentColor = panelConfig.TextColor;
        outlineColorNode?.CurrentColor = panelConfig.OutlineColor;
        backgroundAlphaNode?.SetValueSilent(panelConfig.Alpha);
        buttonAlphaNode?.SetValueSilent(panelConfig.ButtonAlpha);

        // Layout Section
        scaleNode?.SetValueSilent(panelConfig.Scale);
        widthNode?.SetValueSilent(panelConfig.Width);
        listOffsetNode?.SetValueSilent(panelConfig.ListXOffset);
        itemSpacingNode?.SetValueSilent(panelConfig.ItemSpacing);
        alignmentNode?.SelectedOption = panelConfig.Alignment;
        showFrameNode?.SetValueSilent(panelConfig.ShowFrame);

        // Interaction Section
        enableMovingNode?.SetValueSilent(panelConfig.EnableMoving);
        autoHideNode?.SetValueSilent(panelConfig.AutoHideWhenEmpty);
        collapsedNode?.SetValueSilent(panelConfig.Collapsed);
        questListPinNode?.SetValueSilent(panelConfig.AttachToQuestList);
    }
}
