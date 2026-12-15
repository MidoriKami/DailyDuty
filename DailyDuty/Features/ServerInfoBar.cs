using System;
using System.Threading.Tasks;
using DailyDuty.Data;
using DailyDuty.Enums;
using DailyDuty.Interfaces;
using DailyDuty.Utilities;
using Dalamud.Game.Gui.Dtr;
using Dalamud.Plugin.Services;
using KamiToolKit.Controls.Builders;

namespace DailyDuty.Features;

public class ServerInfoBar : Feature<ServerInfoBarConfig>, IFrameworkUpdatable {

    public override string DisplayName => Strings.ServerInfoBar_DisplayName;

    public override ServerInfoBarConfig Config { get; protected set; } = null!;

    private IDtrBarEntry? daily;
    private IDtrBarEntry? weekly;
    private IDtrBarEntry? combo;

    public override async Task EnableAsync() {
        Config = await ServerInfoBarConfig.Load();
    }

    public override Task DisableAsync() {
        daily?.Remove();
        daily = null;

        weekly?.Remove();
        weekly = null;

        combo?.Remove();
        combo = null;

        return Task.CompletedTask;
    }

    public override void BuildConfigUi(NodeBuilder builder) => builder
        .Spacer(5.0f)
        .CheckboxRow(Strings.ServerInfoBar_DailyTimer, Config.SoloDaily, val => {
            Config.SoloDaily = val;
            Config.Save();
        })
        .CheckboxRow(Strings.ServerInfoBar_WeeklyTimer, Config.SoloWeekly, val => {
            Config.SoloWeekly = val;
            Config.Save();
        })
        .CheckboxRow(Strings.ServerInfoBar_ToggleableTimer, Config.Combo, val => {
            Config.Combo = val;
            Config.Save();
        })
        .Spacer(5.0f)
        .CheckboxRow(Strings.ServerInfoBar_HideSeconds, Config.HideSeconds, val => {
            Config.HideSeconds = val;
            Config.Save();
        });

    void IFrameworkUpdatable.Update() {
        if (!Enabled) return;

        var nextDailyReset = Time.NextDailyReset();
        var nextWeeklyReset = Time.NextWeeklyReset();
        var now = DateTime.UtcNow;

        var timeUntilDailyReset = nextDailyReset - now;
        var timeUntilWeeklyReset = nextWeeklyReset - now;

        // Solo Daily entry
        if (daily is null && Config.SoloDaily) {
            daily = IDtrBar.Get().Get("DailyDuty - Daily Timer");
            daily.OnClick = _ => System.ConfigWindow.Toggle();
            daily.Tooltip = Strings.ServerInfoBar_ClickOpenConfig;
        }

        if (daily is not null && !Config.SoloDaily) {
            daily.Remove();
            daily = null;
        }

        // Solo Weekly entry
        if (weekly is null && Config.SoloWeekly) {
            weekly = IDtrBar.Get().Get("DailyDuty - Weekly Timer");
            weekly.OnClick = _ => System.ConfigWindow.Toggle();
            weekly.Tooltip = Strings.ServerInfoBar_ClickOpenConfig;
        }

        if (weekly is not null && !Config.SoloWeekly) {
            weekly.Remove();
            weekly = null;
        }

        // Combo entry
        if (combo is null && Config.Combo) {
            combo = IDtrBar.Get().Get("DailyDuty - Combo Timer");
            combo.OnClick = OnComboClick;
        }

        if (combo is not null && !Config.Combo) {
            combo.Remove();
            combo = null;
        }

        // Update text on entries
        daily?.Text = $"{Strings.ServerInfoBar_DailyReset}: {timeUntilDailyReset.FormatTime(Config.HideSeconds)}";
        weekly?.Text = $"{Strings.ServerInfoBar_WeeklyReset}: {timeUntilWeeklyReset.FormatTime(Config.HideSeconds)}";

        if (combo is not null) {
            var mode = Config.CurrentMode;
            var nextGrandCompanyReset = Time.NextGrandCompanyReset();
            combo.Tooltip = string.Join(Environment.NewLine, new[] {
                string.Format(Strings.ServerInfoBar_LeftClickChange, GetModeName(GetNextMode(mode))),
                Strings.ServerInfoBar_RightClickOpenConfig,
            });

            var timeUntilReset = mode switch {
                DtrMode.Daily => timeUntilDailyReset,
                DtrMode.GrandCompany => nextGrandCompanyReset - now,
                DtrMode.Weekly => timeUntilWeeklyReset,
                _ => TimeSpan.Zero,
            };
            combo.Text = $"{GetModeName(mode)}: {timeUntilReset.FormatTime(Config.HideSeconds)}";
        }
    }

    private static DtrMode GetNextMode(DtrMode mode) => mode switch {
        DtrMode.Daily => DtrMode.Weekly,
        DtrMode.Weekly => DtrMode.GrandCompany,
        DtrMode.GrandCompany => DtrMode.Daily,
        _ => throw new Exception("Unknown CurrentMode"),
    };

    private static string GetModeName(DtrMode mode) => mode switch {
        DtrMode.Daily => Strings.ServerInfoBar_DailyReset,
        DtrMode.Weekly => Strings.ServerInfoBar_WeeklyReset,
        DtrMode.GrandCompany => Strings.ServerInfoBar_GrandCompanyReset,
        _ => throw new Exception("Unknown CurrentMode"),
    };

    private void OnComboClick(DtrInteractionEvent obj) {
        switch (obj.ClickType) {
            case MouseClickType.Left:
                Config.CurrentMode = GetNextMode(Config.CurrentMode);
                Config.Save();
                break;

            case MouseClickType.Right:
                System.ConfigWindow.Toggle();
                break;
        }
    }
}

public class ServerInfoBarConfig : FeatureConfigFile<ServerInfoBarConfig> {
    protected override string FileName => "ServerInfoBar.config.json";

    public bool SoloDaily { get; set; }
    public bool SoloWeekly { get; set; }
    public bool Combo { get; set; } = true;
    public bool HideSeconds { get; set; }

    public DtrMode CurrentMode { get; set; } = DtrMode.Daily;
}
