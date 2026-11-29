using System;
using System.Runtime.CompilerServices;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Game.Agent.AgentArgTypes;
using Dalamud.Game.NativeWrapper;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace DailyDuty.Extensions;

public static class AtkValueExtensions {
    extension(AgentReceiveEventArgs args) {
        public unsafe Span<AtkValue> AtkValueSpan
            => new((AtkValue*)args.AtkValues, (int)args.ValueCount);
    }

    extension(AddonArgs addon) {
        public Span<AtkValue> AtkValueSpan
            => addon.Addon.AtkValueSpan;
    }

    extension(AtkUnitBasePtr addon) {
        public unsafe Span<AtkValue> AtkValueSpan
            => new(((AtkUnitBase*)addon.Address)->AtkValues, addon.AtkValuesCount);
    }

    extension(ref AtkValue atkValue) {
        public unsafe bool TryGet<T>(out T result) where T : struct
            => new AtkValuePtr((nint)Unsafe.AsPointer(ref atkValue)).TryGet(out result);
    }
}
