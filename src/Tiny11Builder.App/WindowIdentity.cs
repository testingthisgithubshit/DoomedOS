using System.Runtime.InteropServices;
using Tiny11Builder.Core;

namespace Tiny11Builder.App;

/// <summary>
/// The release folder is <Product>.exe (native launcher) + lib\<Product>.App.exe. The app sets an explicit
/// AppUserModelID and tells the taskbar to relaunch through the top-level launcher, so pinning and jump lists
/// point at <Product>.exe rather than the file inside lib\.
/// </summary>
internal static class WindowIdentity
{
    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PropertyKey key);
        [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value);
        [PreserveSig] int SetValue(ref PropertyKey key, ref PropVariant value);
        [PreserveSig] int Commit();
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct PropertyKey { public Guid Format; public uint Id; }

    [StructLayout(LayoutKind.Explicit, Size = 16)]
    private struct PropVariant { [FieldOffset(0)] public ushort Type; [FieldOffset(8)] public IntPtr Pointer; }

    private const ushort StringValue = 31; // VT_LPWSTR
    private static readonly Guid AppUserModel = new("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");

    [DllImport("shell32.dll")]
    private static extern int SHGetPropertyStoreForWindow(IntPtr window, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore store);

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern int SetCurrentProcessExplicitAppUserModelID(string id);

    public static string? Launcher
    {
        get
        {
            var path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", Branding.ExeName));
            return File.Exists(path) ? path : null;
        }
    }

    public static void ApplyToProcess()
    {
        try { _ = SetCurrentProcessExplicitAppUserModelID(Branding.Name); } catch (Exception error) when (error is DllNotFoundException or EntryPointNotFoundException) { }
    }

    public static void ApplyToWindow(IntPtr window)
    {
        var launcher = Launcher;
        if (launcher is null || window == IntPtr.Zero) return;
        var iid = typeof(IPropertyStore).GUID;
        if (SHGetPropertyStoreForWindow(window, ref iid, out var store) != 0 || store is null) return;
        try
        {
            Set(store, 2, "\"" + launcher + "\"");  // System.AppUserModel.RelaunchCommand
            Set(store, 3, launcher + ",0");            // System.AppUserModel.RelaunchIconResource
            Set(store, 4, Branding.Name);              // System.AppUserModel.RelaunchDisplayNameResource
            Set(store, 5, Branding.Name);              // System.AppUserModel.ID
            store.Commit();
        }
        finally { Marshal.ReleaseComObject(store); }
    }

    private static void Set(IPropertyStore store, uint id, string value)
    {
        var key = new PropertyKey { Format = AppUserModel, Id = id };
        var variant = new PropVariant { Type = StringValue, Pointer = Marshal.StringToCoTaskMemUni(value) };
        try { _ = store.SetValue(ref key, ref variant); }
        finally { Marshal.FreeCoTaskMem(variant.Pointer); }
    }
}
