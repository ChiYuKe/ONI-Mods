using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;

namespace StorageNetwork.UI.WebEditor
{
    internal static class StorageNetworkBrowserLaunch
    {
        internal static void Prepare(ProcessStartInfo startInfo)
        {
            if (startInfo == null)
            {
                throw new ArgumentNullException(nameof(startInfo));
            }
            if (startInfo.UseShellExecute)
            {
                throw new InvalidOperationException("Editor isolation requires an explicit browser executable.");
            }

            // Steam can keep tracking the editor after ONI exits if these values
            // are inherited. Modify only the child's environment, never the game.
            List<string> inheritedSteamKeys = new List<string>();
            foreach (DictionaryEntry entry in startInfo.EnvironmentVariables)
            {
                string key = (string)entry.Key;
                if (key.StartsWith("Steam", StringComparison.OrdinalIgnoreCase))
                {
                    inheritedSteamKeys.Add(key);
                }
            }
            foreach (string key in inheritedSteamKeys)
            {
                startInfo.EnvironmentVariables.Remove(key);
            }
            if (startInfo.Arguments.IndexOf("--disable-background-mode", StringComparison.Ordinal) < 0)
            {
                startInfo.Arguments += " --disable-background-mode";
            }
        }
    }
}
