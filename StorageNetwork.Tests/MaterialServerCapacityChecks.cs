using System;
using StorageNetwork.Buildings;

internal static class MaterialServerCapacityChecks
{
    public static void Verify(Action<bool, string> check)
    {
        foreach (string material in new[] { "Solid", "Liquid", "Gas" })
        {
            string small = "StorageNetworkSmall" + material + "Server";
            string medium = "StorageNetworkMedium" + material + "Server";
            string large = "StorageNetworkLarge" + material + "Server";
            check(StorageNetworkMaterialServerCapacity.Resolve(small, 25000f, 25000f, 100000f, 2500000f) == 25000f, "Preserve default small capacity");
            check(StorageNetworkMaterialServerCapacity.Resolve(medium, 100000f, 25000f, 100000f, 2500000f) == 100000f, "Preserve default medium capacity");
            check(StorageNetworkMaterialServerCapacity.Resolve(small, 25000f, 300000f, 750000f, 2500000f) == 300000f, "Small " + material + " capacity supports 300 t");
            check(StorageNetworkMaterialServerCapacity.Resolve(medium, 100000f, 300000f, 750000f, 2500000f) == 750000f, "Medium " + material + " capacity supports 750 t");
            check(StorageNetworkMaterialServerCapacity.Resolve(large, 2500000f, 300000f, 750000f, 2500000f) == 2500000f, "Large " + material + " capacity supports 2500 t");
            check(StorageNetworkMaterialServerCapacity.MigrateDefaultLimit(small, 25000f, 300000f) == 300000f, "Expand old default limit");
            check(StorageNetworkMaterialServerCapacity.MigrateDefaultLimit(medium, 50000f, 750000f) == 50000f, "Preserve custom lower limit");
            check(StorageNetworkMaterialServerCapacity.MigrateDefaultLimit(small, 25000f, 10000f) == 25000f, "Do not increase limits when capacity decreases");
        }
        foreach (string id in new[] { null, "Unknown", "StorageNetworkSmallColdStorageServer", "StorageNetworkMediumBatteryServer", "StorageNetworkLargeParticleServer", "StorageNetworkCore" })
        {
            check(StorageNetworkMaterialServerCapacity.Resolve(id, 123f, 300000f, 750000f, 2500000f) == 123f, "Keep unrelated capacity: " + id);
            check(StorageNetworkMaterialServerCapacity.MigrateDefaultLimit(id, 25f, 300000f) == 25f, "Keep unrelated limit: " + id);
        }
    }
}
