using System;

namespace StorageNetwork.Buildings
{
    internal static class StorageNetworkMaterialServerCapacity
    {
        internal static float GetDefault(string id)
        {
            switch (id)
            {
                case "StorageNetworkSmallSolidServer":
                case "StorageNetworkSmallLiquidServer":
                case "StorageNetworkSmallGasServer":
                    return 25000f;
                case "StorageNetworkMediumSolidServer":
                case "StorageNetworkMediumLiquidServer":
                case "StorageNetworkMediumGasServer":
                    return 100000f;
                case "StorageNetworkLargeSolidServer":
                case "StorageNetworkLargeLiquidServer":
                case "StorageNetworkLargeGasServer":
                    return 2500000f;
                default:
                    return 0f;
            }
        }

        internal static float Resolve(string id, float capacityKg, float small, float medium, float large)
        {
            switch (GetDefault(id))
            {
                case 25000f: return small;
                case 100000f: return medium;
                case 2500000f: return large;
                default: return capacityKg;
            }
        }

        internal static float MigrateDefaultLimit(string id, float userLimit, float capacityKg)
        {
            float originalCapacity = GetDefault(id);
            // Preserve explicit lower limits and stored contents. Only expand a
            // limit that still equals the original full-capacity default.
            return originalCapacity > 0f && capacityKg > originalCapacity &&
                Math.Abs(userLimit - originalCapacity) < 0.1f ? capacityKg : userLimit;
        }
    }
}
