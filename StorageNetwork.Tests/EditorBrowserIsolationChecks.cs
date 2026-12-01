using System;
using System.Diagnostics;
using StorageNetwork.UI.WebEditor;

internal static class EditorBrowserIsolationChecks
{
    private const string OniSteamAppId = "457140";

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
                info.EnvironmentVariables[key] = OniSteamAppId;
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
    }
}
