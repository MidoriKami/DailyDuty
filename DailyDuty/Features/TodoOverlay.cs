using System.Collections.Generic;
using System.Numerics;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using DailyDuty.Data;
using DailyDuty.Interfaces;
using DailyDuty.Nodes.Overlay;
using Dalamud.Plugin.Services;
using KamiToolKit.UI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using KamiToolKit.UI.Overlays.UiOverlay;

namespace DailyDuty.Features;

public class TodoOverlay : Feature<TodoOverlayConfig> {

    public override string DisplayName => Strings.TodoOverlay_DisplayName;

    public override TodoOverlayConfig Config { get; protected set; } = null!;

    private OverlayController? overlayController;

    private readonly Dictionary<TodoPanelConfig, TodoPanelNode> panelNodes = [];

    private TodoPanelEditNode? panelEditNode;
    private TodoPanelConfig? selectedPanel;
    private DropDownNode<TodoPanelConfig>? dropDownNode;
    private TextNode? selectPanelWarningNode;
    private CircleButtonNode? deleteButtonNode;

    public override async Task EnableAsync() {
        Config = await TodoOverlayConfig.Load();

        overlayController = new OverlayController();
        await overlayController.EnableAsync();

        await IFramework.Get().Run(BuildPanelNodes);
    }

    public override async Task DisableAsync() {
        await overlayController.DisposeAsyncSafe();
        overlayController = null;

        panelNodes.Clear();

        panelEditNode = null;
        selectedPanel = null;
        dropDownNode = null;
        selectPanelWarningNode = null;
        deleteButtonNode = null;
    }

    public override void BuildConfigUi(NodeBuilder builder) => builder
        .TabbedContent(tabBuilder => tabBuilder
            .AddTab(Strings.ConfigNodeBase_FeatureSettings, BuildSettingsTab)
            .AddTab(Strings.TodoOverlay_Panels, BuildEditTab));

    private void BuildSettingsTab(NodeBuilder builder) => builder
        .Spacer(10.0f)
        .VerticalList(generalSettingsBuilder => generalSettingsBuilder
            .CheckboxRow(Strings.TodoOverlay_HideInDuties, Config.HideInDuties, val => {
                Config.HideInDuties = val;
                Config.Save();
            })
            .CheckboxRow(Strings.TodoOverlay_HideInQuests, Config.HideDuringQuests, val => {
                Config.HideDuringQuests = val;
                Config.Save();
            }), node => {
            node.FirstItemSpacing = 5.0f;
            node.ItemSpacing = 4.0f;
        });

    private void BuildEditTab(NodeBuilder builder) => builder
        .Spacer(10.0f)
        .VerticalList(verticalListBuilder => verticalListBuilder
            .RatioSplit([0.9f, 0.05f, 0.05f],
                configRatio => {
                    configRatio.LayoutFill = LayoutFill.Horizontal;
                    configRatio.ShowSeparators = false;
                },
                comboBuilder => comboBuilder.Combo(
                    Config.Panels,
                    OnEditPanelSelected,
                    panel => panel.Label,
                    out dropDownNode,
                    configure => configure.PlaceholderString = Strings.TodoOverlay_PanelsPlaceholder
                ),
                addBuilder => addBuilder
                    .CircleButton(CircleButtonIcon.Add, OnAddPanelClicked, button => {
                        button.Size = new Vector2(24.0f, 24.0f);
                    }),
                removeBuilder => removeBuilder
                    .CircleButton(CircleButtonIcon.Cross, OnRemovePanelClicked, out deleteButtonNode, button => {
                        button.Size = new Vector2(24.0f, 24.0f);
                        button.IsEnabled = false;
                    }))
            .Spacer(8.0f)
            .FittedContent(
                firstPage => firstPage.TextWarningFilled(Strings.TodoOverlay_SelectPanel, out selectPanelWarningNode),
                secondPage => secondPage.AddNode(panelEditNode = new TodoPanelEditNode {
                    IsVisible = false,
                    OnPanelNameChanged = () => dropDownNode?.RefreshLabel(),
                }))
        );

    private void OnAddPanelClicked() {
        selectedPanel = new TodoPanelConfig();

        Config.Panels.Add(selectedPanel);
        Config.Save();

        AddPanelNode(selectedPanel);

        selectPanelWarningNode?.IsVisible = false;
        panelEditNode?.IsVisible = true;

        dropDownNode?.Options = Config.Panels;
        dropDownNode?.SelectedOption = selectedPanel;

        OnEditPanelSelected(selectedPanel);
    }

    private void OnRemovePanelClicked() {
        if (selectedPanel is null) return;

        Config.Panels.Remove(selectedPanel);
        Config.Save();

        RemovePanelNode(selectedPanel);

        dropDownNode?.Options = Config.Panels;
        dropDownNode?.SelectedOption = null;

        selectPanelWarningNode?.IsVisible = true;
        panelEditNode?.IsVisible = false;
    }

    private void OnEditPanelSelected(TodoPanelConfig selectedPanelConfig) {
        selectedPanel = selectedPanelConfig;

        deleteButtonNode?.IsEnabled = true;
        selectPanelWarningNode?.IsVisible = false;
        panelEditNode?.IsVisible = true;

        panelEditNode?.LoadPanelData(selectedPanelConfig, Config);
    }

    private void BuildPanelNodes() {
        if (overlayController is null) return;

        foreach (var panel in Config.Panels) {
            AddPanelNode(panel);
        }
    }

    private void AddPanelNode(TodoPanelConfig panel) {
        if (overlayController is null) return;
        if (panelNodes.ContainsKey(panel)) return;

        var node = new TodoPanelNode(panel, Config) {
            Size = new Vector2(panel.Width, 50.0f),
        };

        overlayController.AddNode(node);
        panelNodes[panel] = node;
    }

    private void RemovePanelNode(TodoPanelConfig panel) {
        if (overlayController is null) return;
        if (!panelNodes.Remove(panel, out var node)) return;

        overlayController.RemoveNode(node);
    }
}

public class TodoOverlayConfig : FeatureConfigFile<TodoOverlayConfig> {
    protected override string FileName => "TodoList.config.json";

    public bool HideInDuties { get; set; }
    public bool HideDuringQuests { get; set; }
    public List<TodoPanelConfig> Panels { get; set; } = [];
}

public class TodoPanelConfig {
    public Vector2? Position { get; set; }
    public float Scale { get; set; } = 1.0f;
    public string Label { get; set; } = Strings.TodoOverlay_NewPanel;
    public bool ShowFrame { get; set; } = true;
    public bool Collapsed { get; set; }
    public VerticalListAlignment Alignment { get; set; } = VerticalListAlignment.Left;
    public HashSet<string> Modules { get; set; } = [];
    public Vector4 TitleTextColor { get; set; } = ColorHelper.GetColor(50);
    public Vector4 TitleOutlineColor { get; set; } = ColorHelper.GetColor(54);
    public Vector4 TextColor { get; set; } = ColorHelper.GetColor(1);
    public Vector4 OutlineColor { get; set; } = ColorHelper.GetColor(53);
    public int ItemSpacing { get; set; }
    public float Alpha { get; set; } = 1.0f;
    public float ButtonAlpha { get; set; } = 1.0f;
    public int Width { get; set; } = 225;
    public int ListXOffset { get; set; } = 18;
    public bool AttachToQuestList { get; set; }
    public bool AutoHideWhenEmpty { get; set; }

    [JsonIgnore]
    public bool EnableMoving { get; set; }

    [JsonIgnore]
    public bool IsDirty { get; set; }
}

