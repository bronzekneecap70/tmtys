using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;

namespace Tmtys.App.Services;

/// <summary>
/// "Start with Windows": a shortcut in the user's own Startup folder (no registry, no admin).
/// The shortcut starts the program hidden in the tray ("--tray"). Off by default.
/// </summary>
public static class StartWithWindows
{
    private static string LinkPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), "Take Me To Your Speaker.lnk");

    public static bool IsOn => File.Exists(LinkPath);

    /// <summary>Turns it on or off. Returns false when Windows did not allow it.</summary>
    public static bool Set(bool on)
    {
        try
        {
            if (!on) { if (File.Exists(LinkPath)) File.Delete(LinkPath); Log.Info("Start with Windows: off"); return true; }
            var exe = Environment.ProcessPath ?? throw new IOException("No program path");
            var link = (IShellLinkW)new ShellLink();
            link.SetPath(exe);
            link.SetArguments("--tray");
            link.SetWorkingDirectory(Path.GetDirectoryName(exe)!);
            link.SetDescription("Take Me To Your Speaker (starts in the tray)");
            ((IPersistFile)link).Save(LinkPath, true);
            Log.Info("Start with Windows: on");
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or COMException)
        {
            Log.Warn("Start with Windows: " + ex.Message);
            return false;
        }
    }

    /// <summary>After a new version replaces the old exe, the shortcut points at the new one.</summary>
    public static void Refresh()
    {
        if (IsOn) Set(true);
    }

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    private class ShellLink { }

    [ComImport, InterfaceType(ComInterfaceType.InterfaceIsIUnknown), Guid("000214F9-0000-0000-C000-000000000046")]
    private interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder pszFile, int cchMaxPath, IntPtr pfd, int fFlags);
        void GetIDList(out IntPtr ppidl);
        void SetIDList(IntPtr pidl);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder pszName, int cchMaxName);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder pszDir, int cchMaxPath);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder pszArgs, int cchMaxPath);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
        void GetHotkey(out short pwHotkey);
        void SetHotkey(short wHotkey);
        void GetShowCmd(out int piShowCmd);
        void SetShowCmd(int iShowCmd);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] System.Text.StringBuilder pszIconPath, int cchIconPath, out int piIcon);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, int dwReserved);
        void Resolve(IntPtr hwnd, int fFlags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
    }
}
