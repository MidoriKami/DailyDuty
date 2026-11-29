using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using DailyDuty.Data;
using DailyDuty.Interfaces;
using DailyDuty.NativeListItems;
using DailyDuty.Nodes.Module;
using DailyDuty.Utilities;
using Dalamud.Interface;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Component.GUI;
using KamiToolKit.UI;
using KamiToolKit.Controls.Builders;
using KamiToolKit.Core.Enums;
using KamiToolKit.Core.Extensions;
using KamiToolKit.Services.Controllers;
using KamiToolKit.UI.Nodes;
using KamiToolKit.UI.Nodes.Components;
using Lumina.Excel.Sheets;

namespace DailyDuty.Features;

public class DutyFinder : Feature<DutyFinderConfig> {

    public override string DisplayName => Strings.DutyFinder_DisplayName;

    public override DutyFinderConfig Config { get; protected set; } = null!;

    private AddonController<AddonContentsFinder>? addonController;

    private TextNode? timerTextNode;
    private TextButtonNode? openDailyDutyButton;

    private NativeListController<AddonContentsFinder, ContentsFinderListItem>? cloverListController;
    private readonly Dictionary<uint, WondrousTailsNode> imageNodes = [];
    private Dictionary<uint, List<uint>>? wondrousTailsDuties;

    public override async Task EnableAsync() {
        Config = await DutyFinderConfig.Load();

        unsafe {
            addonController = new AddonController<AddonContentsFinder> {
                AddonName = "ContentsFinder",
                OnSetup = SetupContentsFinder,
                OnUpdate = UpdateContentsFinder,
                OnFinalize = FinalizeContentsFinder,
            };
        }

        await addonController.EnableAsync();

        unsafe {
            cloverListController = new NativeListController<AddonContentsFinder, ContentsFinderListItem> {
                AddonName = "ContentsFinder",
                GetPopulatorNode = GetPopulatorMethod,
                ShouldModifyElement = ShouldModifyElementMethod,
                UpdateElement = UpdateElementMethod,
                ResetElement = ResetElementMethod,
            };
        }

        await cloverListController.EnableAsync();
    }

    public override async Task DisableAsync() {
        await cloverListController.DisposeAsyncSafe();
        cloverListController = null;

        imageNodes.Clear();
        wondrousTailsDuties = null;

        await addonController.DisposeAsyncSafe();
        addonController = null;

        timerTextNode = null;
        openDailyDutyButton = null;
    }

    public override void BuildConfigUi(NodeBuilder builder) => builder
        .TabbedContent(tabBuilder => tabBuilder
            .AddTab(Strings.ConfigNodeBase_FeatureSettings, BuildSettingsTab)
            .AddTab(Strings.WondrousTails_Overlay, BuildWondrousTailsTab));

    private void BuildSettingsTab(NodeBuilder builder) => builder
        .Spacer(5.0f)
        .Row(Strings.DutyFinder_HideSeconds, rowBuilder => rowBuilder
            .Checkbox("", Config.HideSeconds, val => {
                Config.HideSeconds = val;
                Config.Save();
            }))
        .Row(Strings.DutyFinder_TextColor, rowBuilder => rowBuilder
            .ColorEdit4(Config.Color, ColorHelper.GetColor(8), color => {
                Config.Color = color;
                Config.Save();
            }))
        .Spacer(5.0f)
        .Row(Strings.DutyFinder_ShowOpenButton, rowBuilder => rowBuilder
            .Checkbox("", Config.OpenDailyDutyButton, val => {
                Config.OpenDailyDutyButton = val;
                Config.Save();
            }));

    private void BuildWondrousTailsTab(NodeBuilder builder) => builder
        .Spacer(10.0f)
        .TextCentered(Strings.WondrousTails_FeatureOptions, 14)
        .Separator()
        .Spacer(5.0f)
        .VerticalList(overlaySettingsBuilder => overlaySettingsBuilder
            .Checkbox(Strings.WondrousTails_CloverIndicator, Config.CloverIndicator, val => {
                Config.CloverIndicator = val;
                Config.Save();
            })
            .Checkbox(Strings.WondrousTails_ColorDutyFinderText, Config.ColorDutyFinderText, val => {
                Config.ColorDutyFinderText = val;
                Config.Save();
            })
            .Row(Strings.WondrousTails_DutyFinderColor, rowBuilder => rowBuilder
                .ColorEdit4(Config.DutyFinderColor, KnownColor.Yellow.Vector(), color => {
                    Config.DutyFinderColor = color;
                    Config.Save();
                })), node => {
            node.FirstItemSpacing = 5.0f;
            node.ItemSpacing = 4.0f;
        });

    private unsafe void SetupContentsFinder(AddonContentsFinder* addon) {
        var targetNode = addon->DutyList->CategoryItemRendererList->AtkComponentListItemRenderer->ComponentNode;
        if (targetNode is null) return;

        timerTextNode = new TextNode {
            Position = new Vector2(targetNode->X, targetNode->Y),
            Size = new Vector2(targetNode->Width, targetNode->Height),
            AlignmentType = AlignmentType.Center,
            TextTooltip = Strings.DutyFinder_NextReset,
            String = "0:00:00:00",
            TextColor = Config.Color,
            IsVisible = false,
        };
        timerTextNode.AttachNode(targetNode);

        openDailyDutyButton = new TextButtonNode {
            Position = new Vector2(50.0f, 622.0f),
            Size = new Vector2(130.0f, 28.0f),
            IsVisible = true,
            String = Strings.DutyFinder_OpenDailyDuty,
        };
        openDailyDutyButton.AddEvent(AtkEventType.ButtonClick, () => System.ConfigWindow.Toggle());
        openDailyDutyButton.AttachNode(addon->RootNode);

        // Launch a task to get all the active duty tasks.
        // Hopefully this'll be done before the user selects a tab with valid duties.
        Task.Run(() => {
            wondrousTailsDuties ??= [];
            wondrousTailsDuties.Clear();

            foreach (var index in Enumerable.Range(0, 16)) {
                var tailsTaskId = PlayerState.Instance()->WeeklyBingoOrderData[index];
                var tailsDuties = IDataManager.Get().GetDutiesForOrderData(tailsTaskId).Select(cfc => cfc.RowId).ToList();
                wondrousTailsDuties.Add((uint)index, tailsDuties);
            }
        });
    }

    private unsafe void UpdateContentsFinder(AddonContentsFinder* addon) {
        var nextReset = Time.NextDailyReset();
        var timeRemaining = nextReset - DateTime.UtcNow;

        timerTextNode?.String = timeRemaining.FormatTime(Config.HideSeconds);
        timerTextNode?.TextColor = Config.Color;

        if (timerTextNode?.IsVisible != addon->SelectedRadioButton is 0) {
            timerTextNode?.IsVisible = addon->SelectedRadioButton is 0;
            addon->UpdateCollisionNodeList(false);
        }

        openDailyDutyButton?.IsVisible = Config.OpenDailyDutyButton;
    }

    private unsafe void FinalizeContentsFinder(AddonContentsFinder* _) {
        timerTextNode?.Dispose();
        timerTextNode = null;

        openDailyDutyButton?.Dispose();
        openDailyDutyButton = null;
    }

    private static unsafe AtkComponentListItemRenderer* GetPopulatorMethod(AddonContentsFinder* addonContentsFinder)
        => addonContentsFinder->DutyList->GetComponentItemRendererById(6);

    private unsafe bool ShouldModifyElementMethod(AddonContentsFinder* addonContentsFinder, ContentsFinderListItem listItem) {
        if (Config is { CloverIndicator: false, ColorDutyFinderText: false }) return false;
        if (listItem.ContentType is not ContentsType.Regular) return false;

        return IsTailsTask(listItem.ContentsFinderCondition);
    }

    private unsafe void UpdateElementMethod(AddonContentsFinder* addonContentsFinder, ContentsFinderListItem listItem) {
        var contentFinderCondition = listItem.ContentsFinderCondition;

        // If clover is enabled
        if (Config.CloverIndicator) {

            // And it is attached already, update it
            if (imageNodes.TryGetValue(listItem.NodeId, out var node)) {
                node.IsVisible = true;
                node.IsTaskAvailable = IsTaskAvailable(contentFinderCondition);
            }

            // else make it and attach it
            else {
                listItem.DutyNameTextNode->Width = (ushort)(listItem.DutyNameTextNode->Width - 24.0f);

                var newNode = new WondrousTailsNode {
                    Size = new Vector2(24.0f, 24.0f),
                    Position = new Vector2(listItem.DutyNameTextNode->X + listItem.DutyNameTextNode->Width, 0.0f),
                    IsTaskAvailable = IsTaskAvailable(contentFinderCondition),
                    TextTooltip = Strings.WondrousTailsNode_DutyNotification,
                };
                newNode.AttachNode(listItem.DutyNameTextNode, NodePosition.AfterTarget);

                cloverListController!.AddNode(listItem, newNode);

                // On click open the wondrous tails book!
                newNode.AddEvent(AtkEventType.MouseClick, () => {
                    const uint wondrousTailsBookItemId = 2002023;

                    if (InventoryManager.Instance()->GetInventoryItemCount(wondrousTailsBookItemId) == 1) {
                        AgentInventoryContext.Instance()->UseItem(wondrousTailsBookItemId);
                    }
                });

                newNode.AddLinkedEvent((AtkEventListener*)listItem.TryGetListItemRenderer(), 0,
                    AtkEventType.MouseOver, AtkEventType.MouseOut, AtkEventType.MouseDown, AtkEventType.MouseUp
                );

                imageNodes.Add(listItem.NodeId, newNode);
            }
        }

        if (Config.ColorDutyFinderText) {
            if (IsTaskAvailable(contentFinderCondition)) {
                listItem.DutyNameTextNode->TextColor = Config.DutyFinderColor.ToByteColor();
            }
            else {
                listItem.DutyNameTextNode->TextColor = listItem.LevelTextNode->TextColor;
            }
        }
        else {
            listItem.DutyNameTextNode->TextColor = listItem.LevelTextNode->TextColor;
        }
    }

    private unsafe void ResetElementMethod(AddonContentsFinder* addonContentsFinder, ContentsFinderListItem listItem) {
        // Remove node
        if (imageNodes.TryGetValue(listItem.NodeId, out var node)) {
            listItem.DutyNameTextNode->Width = (ushort)(listItem.DutyNameTextNode->Width + 24.0f);

            imageNodes.Remove(listItem.NodeId);
            cloverListController!.RemoveNode(node);
        }

        // Reset Color
        listItem.DutyNameTextNode->TextColor = listItem.LevelTextNode->TextColor;
    }

    private bool IsTailsTask(ContentFinderCondition cfc)
        => wondrousTailsDuties?.Values.Any(dutyList => dutyList.Contains(cfc.RowId)) ?? false;

    private bool IsTaskAvailable(ContentFinderCondition cfc) {
        var taskState = GetStatusForDuty(cfc.RowId);
        return taskState is PlayerState.WeeklyBingoTaskStatus.Claimable or PlayerState.WeeklyBingoTaskStatus.Open;
    }

    private unsafe PlayerState.WeeklyBingoTaskStatus? GetStatusForDuty(uint cfc) {
        foreach (var (taskId, dutyList) in wondrousTailsDuties ?? []) {
            if (dutyList.Contains(cfc)) {
                return PlayerState.Instance()->GetWeeklyBingoTaskStatus((int)taskId);
            }
        }

        return null;
    }
}

public class DutyFinderConfig : FeatureConfigFile<DutyFinderConfig> {
    protected override string FileName => "DutyFinderEnhancements.config.json";

    public Vector4 Color { get; set; } = ColorHelper.GetColor(8);
    public bool HideSeconds { get; set; }
    public bool OpenDailyDutyButton { get; set; } = true;

    public bool CloverIndicator { get; set; } = true;
    public bool ColorDutyFinderText { get; set; }
    public Vector4 DutyFinderColor { get; set; } = KnownColor.Yellow.Vector();
}
