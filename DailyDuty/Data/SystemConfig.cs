using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace DailyDuty.Data;

public class SystemConfig : FileBase<SystemConfig> {
    protected override string FileName => "system.config.json";
    public override int Version => 4;

    public bool EnableSceneEventLogging { get; set; }
    public bool IsDebugMode { get; set; }

    public HashSet<string> EnabledModules { get; set; } = [];

    protected override bool TryMigrateStep(ref int fileVersion, JsonObject fileData) {
        switch (fileVersion) {
            case < 3:
                // Older configs may have version 0, 1, or 2 due to a bug.
                // These configs remain structurally valid; bump directly to v3.
                fileVersion = 3;
                return true;

            case 3:
                var legacyIdentifiers = System.Controller.Toggleables
                    .ToDictionary(toggleable => toggleable.DisplayName, toggleable => toggleable.GetType().Name);

                var enabledModules = fileData[nameof(EnabledModules)]?.Deserialize<HashSet<string>>() ?? [];

                fileData[nameof(EnabledModules)] = JsonSerializer.
                    SerializeToNode(enabledModules
                        .Select(identifier => legacyIdentifiers.GetValueOrDefault(identifier, identifier))
                        .ToHashSet()
                    );

                fileVersion = 4;
                return true;
        }

        return base.TryMigrateStep(ref fileVersion, fileData);
    }
}
