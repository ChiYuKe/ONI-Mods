using System;
using System.Diagnostics;
using StorageNetwork.Buildings;
using StorageNetwork.UI.WebEditor;

internal static class EditorBrowserAndCapacityChecks
{
    public static void Verify(Action<bool, string> check)
    {
        const string parentKey = "SteamStorageNetworkIsolationTest";
        string original = Environment.GetEnvironmentVariable(parentKey);
        try
        {
            Environment.SetEnvironmentVariable(parentKey, "parent");
            ProcessStartInfo info = new ProcessStartInfo("browser.exe", "--app=\"http://127.0.0.1:1234/?id=42\" --new-window")
            {
                UseShellExecute = false
            };
            foreach (string key in new[] { "SteamAppId", "SteamGameId", "SteamClientLaunch", "SteamOverlayGameId", "sTeAmCustom" })
            {
                info.EnvironmentVariables[key] = "457140";
            }
            info.EnvironmentVariables["STORAGE_NETWORK_TEST"] = "preserved";
            string arguments = info.Arguments;
            StorageNetworkBrowserLaunch.Prepare(info);
            foreach (string key in info.EnvironmentVariables.Keys)
            {
                check(!key.StartsWith("Steam", StringComparison.OrdinalIgnoreCase), "Editor does not inherit Steam variable " + key);
            }
            check(Environment.GetEnvironmentVariable(parentKey) == "parent", "Game environment remains unchanged");
            check(info.EnvironmentVariables["STORAGE_NETWORK_TEST"] == "preserved", "Unrelated child environment remains unchanged");
            check(info.FileName == "browser.exe" && !info.UseShellExecute, "Explicit browser executable remains unchanged");
            check(info.Arguments == arguments + " --disable-background-mode", "Editor URL and launch arguments remain unchanged");
            StorageNetworkBrowserLaunch.Prepare(info);
            check(info.Arguments == arguments + " --disable-background-mode", "Repeated preparation does not duplicate flags");
            bool rejected = false;
            try { StorageNetworkBrowserLaunch.Prepare(new ProcessStartInfo { UseShellExecute = true }); }
            catch (InvalidOperationException) { rejected = true; }
            check(rejected, "Shell launches cannot silently bypass environment isolation");
        }
        finally
        {
            Environment.SetEnvironmentVariable(parentKey, original);
        }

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
