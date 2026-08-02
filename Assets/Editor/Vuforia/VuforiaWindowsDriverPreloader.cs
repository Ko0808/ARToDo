#if UNITY_EDITOR_WIN
using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Preloads Vuforia's Windows Play Mode driver from its absolute Unicode path.
///
/// Vuforia Engine 11.4.4 can fail to resolve UnityDriver.dll by file name when
/// the Unity project is stored below a path containing non-ASCII characters.
/// Loading the module before Vuforia initializes lets the native loader reuse
/// the already loaded driver.
/// </summary>
[InitializeOnLoad]
internal static class VuforiaWindowsDriverPreloader
{
    private const string PackageAssetPath = "Packages/com.ptc.vuforia.engine/package.json";
    private const string DriverRelativePath = "Vuforia/Plugins/Windows/x64/UnityDriver.dll";

    private static IntPtr s_DriverHandle;

    static VuforiaWindowsDriverPreloader()
    {
        EditorApplication.delayCall += PreloadDriver;
    }

    private static void PreloadDriver()
    {
        if (s_DriverHandle != IntPtr.Zero)
        {
            return;
        }

        UnityEditor.PackageManager.PackageInfo packageInfo =
            UnityEditor.PackageManager.PackageInfo.FindForAssetPath(PackageAssetPath);
        if (packageInfo == null)
        {
            Debug.LogWarning("Vuforia package was not found; skipped Windows driver preload.");
            return;
        }

        string driverPath = Path.GetFullPath(
            Path.Combine(packageInfo.resolvedPath, DriverRelativePath));

        if (!File.Exists(driverPath))
        {
            Debug.LogError($"Vuforia Windows driver was not found: {driverPath}");
            return;
        }

        s_DriverHandle = LoadLibraryW(driverPath);
        if (s_DriverHandle == IntPtr.Zero)
        {
            int errorCode = Marshal.GetLastWin32Error();
            Debug.LogError(
                $"Failed to preload Vuforia Windows driver ({errorCode}): " +
                new Win32Exception(errorCode).Message);
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadLibraryW(string libraryPath);
}
#endif
