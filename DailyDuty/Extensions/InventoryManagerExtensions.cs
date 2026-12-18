using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;

namespace DailyDuty.Extensions;

public static class InventoryManagerExtensions {
    extension(ref InventoryManager inventoryManager) {
        public unsafe bool TryUseItem(uint itemId) {
            if (inventoryManager.GetInventoryItemCount(itemId) > 0) {
                AgentInventoryContext.Instance()->UseItem(itemId);
                return true;
            }

            return false;
        }
    }
}
