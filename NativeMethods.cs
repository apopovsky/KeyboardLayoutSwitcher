using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace KeyboardLayoutSwitcher;

internal static partial class NativeMethods
{
    public const int WM_INPUT = 0x00FF;
    public const int WM_INPUT_DEVICE_CHANGE = 0x00FE;
    public const int WM_SETTINGCHANGE = 0x001A;
    private const int WM_INPUTLANGCHANGEREQUEST = 0x0050;
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1 = 19;
    private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
    private const int DWMWA_CAPTION_COLOR = 35;
    private const int DWMWA_TEXT_COLOR = 36;
    private static readonly IntPtr HWND_BROADCAST = new(0xFFFF);

    public static readonly int WM_SHOWME = (int)RegisterWindowMessage("KeyboardLayoutSwitcher_ShowWindow");

    private const uint RID_INPUT = 0x10000003;
    private const uint RIDI_DEVICENAME = 0x20000007;
    private const uint RIDEV_INPUTSINK = 0x00000100;
    private const uint RIDEV_DEVNOTIFY = 0x00002000;
    private const uint RIM_TYPEKEYBOARD = 1;
    private const ushort HID_USAGE_PAGE_GENERIC = 0x01;
    private const ushort HID_USAGE_GENERIC_KEYBOARD = 0x06;
    private const ushort RI_KEY_BREAK = 0x01;
    private const uint KLF_ACTIVATE = 0x00000001;
    private const uint KLF_SUBSTITUTE_OK = 0x00000002;

    private const uint FILE_SHARE_READ = 0x00000001;
    private const uint FILE_SHARE_WRITE = 0x00000002;
    private const uint OPEN_EXISTING = 3;

    private const int CR_SUCCESS = 0;
    private const uint CM_DRP_DEVICEDESC = 0x00000001;
    private const uint CM_DRP_FRIENDLYNAME = 0x0000000D;

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUTDEVICE
    {
        public ushort UsagePage;
        public ushort Usage;
        public uint Flags;
        public IntPtr Target;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUTDEVICELIST
    {
        public IntPtr Device;
        public uint Type;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWINPUTHEADER
    {
        public uint Type;
        public uint Size;
        public IntPtr Device;
        public IntPtr WParam;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RAWKEYBOARD
    {
        public ushort MakeCode;
        public ushort Flags;
        public ushort Reserved;
        public ushort VKey;
        public uint Message;
        public uint ExtraInformation;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct GUITHREADINFO
    {
        public int cbSize;
        public uint flags;
        public IntPtr hwndActive;
        public IntPtr hwndFocus;
        public IntPtr hwndCapture;
        public IntPtr hwndMenuOwner;
        public IntPtr hwndMoveSize;
        public IntPtr hwndCaret;
        public RECT rcCaret;
    }

    internal readonly record struct RawKeyboardEvent(IntPtr DeviceHandle, bool IsKeyDown);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint RegisterWindowMessage(string message);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterRawInputDevices(RAWINPUTDEVICE[] devices, uint deviceCount, uint deviceSize);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetRawInputDeviceList([Out] RAWINPUTDEVICELIST[]? devices, ref uint deviceCount, uint deviceSize);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetRawInputDeviceInfo(IntPtr device, uint command, StringBuilder? data, ref uint dataSize);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetRawInputData(IntPtr rawInput, uint command, [Out] byte[]? data, ref uint dataSize, uint headerSize);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr LoadKeyboardLayout(string keyboardLayoutId, uint flags);

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("user32.dll")]
    private static extern bool GetGUIThreadInfo(uint threadId, ref GUITHREADINFO lpgui);

    [DllImport("user32.dll")]
    private static extern IntPtr GetKeyboardLayout(uint threadId);

    [DllImport("user32.dll")]
    private static extern IntPtr PostMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern IntPtr ActivateKeyboardLayout(IntPtr keyboardLayout, uint flags);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(
        string fileName,
        uint desiredAccess,
        uint shareMode,
        IntPtr securityAttributes,
        uint creationDisposition,
        uint flagsAndAttributes,
        IntPtr templateFile);

    [DllImport("hid.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool HidD_GetProductString(SafeFileHandle hidDeviceObject, StringBuilder buffer, uint bufferLength);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int dwAttribute, ref int pvAttribute, int cbAttribute);

    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr hwnd, string? pszSubAppName, string? pszSubIdList);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Locate_DevNodeW(out uint deviceInstance, string deviceId, uint flags);

    [DllImport("cfgmgr32.dll")]
    private static extern int CM_Get_Parent(out uint parentDeviceInstance, uint deviceInstance, uint flags);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    private static extern int CM_Get_DevNode_Registry_PropertyW(
        uint deviceInstance,
        uint property,
        out uint registryDataType,
        StringBuilder? buffer,
        ref uint bufferSize,
        uint flags);

    [GeneratedRegex(@"VID_?(?:[0-9A-F]{2})?([0-9A-F]{4})", RegexOptions.IgnoreCase)]
    private static partial Regex VendorIdRegex();

    [GeneratedRegex(@"PID_?([0-9A-F]{4})", RegexOptions.IgnoreCase)]
    private static partial Regex ProductIdRegex();

    public static bool IsSystemDarkMode()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            if (key?.GetValue("AppsUseLightTheme") is int value)
            {
                return value == 0;
            }
        }
        catch
        {
            // Fall back to light mode if registry access is unavailable.
        }

        return false;
    }

    public static void ApplyWindowTitleBarTheme(IntPtr handle, bool isDark, Color captionColor, Color textColor)
    {
        if (handle == IntPtr.Zero)
        {
            return;
        }

        try
        {
            var darkValue = isDark ? 1 : 0;
            if (DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE, ref darkValue, sizeof(int)) != 0)
            {
                _ = DwmSetWindowAttribute(handle, DWMWA_USE_IMMERSIVE_DARK_MODE_BEFORE_20H1, ref darkValue, sizeof(int));
            }

            var captionColorRef = ToColorRef(captionColor);
            _ = DwmSetWindowAttribute(handle, DWMWA_CAPTION_COLOR, ref captionColorRef, sizeof(int));

            var textColorRef = ToColorRef(textColor);
            _ = DwmSetWindowAttribute(handle, DWMWA_TEXT_COLOR, ref textColorRef, sizeof(int));
        }
        catch
        {
            // Older Windows versions may not support DWM caption attributes.
        }
    }

    private static int ToColorRef(Color color) => color.R | (color.G << 8) | (color.B << 16);

    public static void ApplyControlScrollBarTheme(IntPtr handle, bool isDark)
    {
        if (handle == IntPtr.Zero)
        {
            return;
        }

        try
        {
            _ = SetWindowTheme(handle, isDark ? "DarkMode_Explorer" : "Explorer", null);
        }
        catch
        {
            // Ignore on older Windows versions without DarkMode_Explorer.
        }
    }

    public static KeyboardKind InferKeyboardKind(string devicePath)
    {
        if (devicePath.Contains("ACPI", StringComparison.OrdinalIgnoreCase) ||
            devicePath.Contains("PNP030", StringComparison.OrdinalIgnoreCase))
        {
            return KeyboardKind.Internal;
        }

        if (devicePath.Contains("00001812", StringComparison.OrdinalIgnoreCase) ||
            devicePath.Contains("BTHENUM", StringComparison.OrdinalIgnoreCase) ||
            devicePath.Contains("BTHLE", StringComparison.OrdinalIgnoreCase))
        {
            return KeyboardKind.Bluetooth;
        }

        return KeyboardKind.External;
    }

    public static void NotifyExistingInstance()
    {
        if (WM_SHOWME != 0)
        {
            _ = PostMessage(HWND_BROADCAST, WM_SHOWME, IntPtr.Zero, IntPtr.Zero);
        }
    }

    public static void RegisterKeyboardInput(IntPtr target)
    {
        var devices = new[]
        {
            new RAWINPUTDEVICE
            {
                UsagePage = HID_USAGE_PAGE_GENERIC,
                Usage = HID_USAGE_GENERIC_KEYBOARD,
                Flags = RIDEV_INPUTSINK | RIDEV_DEVNOTIFY,
                Target = target
            }
        };

        if (!RegisterRawInputDevices(devices, (uint)devices.Length, (uint)Marshal.SizeOf<RAWINPUTDEVICE>()))
        {
            throw new InvalidOperationException($"RegisterRawInputDevices failed: {Marshal.GetLastWin32Error()}");
        }
    }

    public static IReadOnlyList<KeyboardDevice> EnumerateKeyboards()
    {
        uint count = 0;
        _ = GetRawInputDeviceList(null, ref count, (uint)Marshal.SizeOf<RAWINPUTDEVICELIST>());
        if (count == 0)
        {
            return Array.Empty<KeyboardDevice>();
        }

        var devices = new RAWINPUTDEVICELIST[count];
        var result = GetRawInputDeviceList(devices, ref count, (uint)Marshal.SizeOf<RAWINPUTDEVICELIST>());
        if (result == uint.MaxValue)
        {
            return Array.Empty<KeyboardDevice>();
        }

        return devices
            .Take((int)result)
            .Where(device => device.Type == RIM_TYPEKEYBOARD)
            .Select(device => CreateKeyboardDevice(device.Device))
            .GroupBy(device => device.DevicePath, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderBy(device => device.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public static IReadOnlyList<KeyboardLayoutInfo> EnumerateInstalledLayouts()
    {
        var substitutes = ReadKeyboardLayoutSubstitutes();
        var layouts = new List<KeyboardLayoutInfo>();

        foreach (var configuredId in ReadPreloadedLayoutIds())
        {
            var effectiveId = substitutes.TryGetValue(configuredId, out var substituteId) ? substituteId : configuredId;
            var handle = LoadKeyboardLayout(configuredId, KLF_SUBSTITUTE_OK);
            var layoutName = ReadLayoutDisplayName(effectiveId) ?? ReadLayoutDisplayName(configuredId);
            var languageName = ReadLanguageDisplayName(configuredId);

            layouts.Add(new KeyboardLayoutInfo
            {
                Id = configuredId,
                ActiveHklId = ToHexId(handle),
                DisplayName = CreateLayoutDisplayName(languageName, layoutName),
                Handle = handle
            });
        }

        return layouts
            .GroupBy(layout => layout.Id, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderBy(layout => layout.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public static RawKeyboardEvent? ReadKeyboardEvent(IntPtr rawInput)
    {
        uint size = 0;
        var headerSize = (uint)Marshal.SizeOf<RAWINPUTHEADER>();
        if (GetRawInputData(rawInput, RID_INPUT, null, ref size, headerSize) == uint.MaxValue || size < headerSize)
        {
            return null;
        }

        var data = new byte[size];
        if (GetRawInputData(rawInput, RID_INPUT, data, ref size, headerSize) == uint.MaxValue)
        {
            return null;
        }

        var pinned = GCHandle.Alloc(data, GCHandleType.Pinned);
        try
        {
            var pointer = pinned.AddrOfPinnedObject();
            var header = Marshal.PtrToStructure<RAWINPUTHEADER>(pointer);
            if (header.Type != RIM_TYPEKEYBOARD)
            {
                return null;
            }

            var keyboard = Marshal.PtrToStructure<RAWKEYBOARD>(IntPtr.Add(pointer, (int)headerSize));
            return new RawKeyboardEvent(header.Device, (keyboard.Flags & RI_KEY_BREAK) == 0);
        }
        finally
        {
            pinned.Free();
        }
    }

    public static bool SwitchForegroundKeyboardLayoutIfNeeded(KeyboardLayoutInfo layout)
    {
        var targetHandle = layout.Handle != IntPtr.Zero
            ? layout.Handle
            : LoadKeyboardLayout(layout.Id, KLF_SUBSTITUTE_OK);
        if (targetHandle == IntPtr.Zero)
        {
            return false;
        }

        var foregroundWindow = GetForegroundWindow();
        if (foregroundWindow == IntPtr.Zero)
        {
            return ActivateKeyboardLayout(targetHandle, 0) != IntPtr.Zero;
        }

        var threadId = GetWindowThreadProcessId(foregroundWindow, out _);
        var currentHandle = GetKeyboardLayout(threadId);
        if (ToHexId(currentHandle).Equals(ToHexId(targetHandle), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var targetWindow = ResolveTargetWindow(foregroundWindow, threadId);
        var activatedHandle = LoadKeyboardLayout(layout.Id, KLF_ACTIVATE | KLF_SUBSTITUTE_OK);
        if (activatedHandle == IntPtr.Zero)
        {
            activatedHandle = targetHandle;
        }

        return PostMessage(targetWindow, WM_INPUTLANGCHANGEREQUEST, IntPtr.Zero, activatedHandle) != IntPtr.Zero;
    }

    private static IntPtr ResolveTargetWindow(IntPtr foregroundWindow, uint threadId)
    {
        var guiInfo = new GUITHREADINFO { cbSize = Marshal.SizeOf<GUITHREADINFO>() };
        if (GetGUIThreadInfo(threadId, ref guiInfo))
        {
            if (guiInfo.hwndFocus != IntPtr.Zero)
            {
                return guiInfo.hwndFocus;
            }

            if (guiInfo.hwndActive != IntPtr.Zero)
            {
                return guiInfo.hwndActive;
            }
        }

        return foregroundWindow;
    }

    private static KeyboardDevice CreateKeyboardDevice(IntPtr handle)
    {
        var path = GetDeviceName(handle);
        var pnpInstanceId = TryCreatePnpInstanceId(path);
        var hidProductName = ReadHidProductString(path);
        var pnpDisplayName = pnpInstanceId is null ? null : ReadBestPnpDisplayName(pnpInstanceId);
        var bestName = ChooseBestHardwareName(hidProductName, pnpDisplayName);
        var kind = InferKeyboardKind(path);
        var isInternal = kind == KeyboardKind.Internal;
        var isBluetooth = kind == KeyboardKind.Bluetooth;
        var hardwareIdentifier = ExtractHardwareIdentifier(path);

        return new KeyboardDevice
        {
            Handle = handle,
            DevicePath = path,
            DisplayName = CreateKeyboardDisplayName(bestName, isInternal, isBluetooth, hardwareIdentifier),
            Detail = pnpInstanceId is null
                ? path
                : $"{pnpInstanceId} · {hardwareIdentifier ?? Localization.Get("pnpIdentifier")}",
            Kind = kind
        };
    }

    public static string FormatFallbackDeviceName(string devicePath)
    {
        var isInternal = devicePath.Contains("ACPI", StringComparison.OrdinalIgnoreCase) ||
                         devicePath.Contains("PNP030", StringComparison.OrdinalIgnoreCase);
        var isBluetooth = devicePath.Contains("00001812", StringComparison.OrdinalIgnoreCase) ||
                          devicePath.Contains("BTHENUM", StringComparison.OrdinalIgnoreCase) ||
                          devicePath.Contains("BTHLE", StringComparison.OrdinalIgnoreCase);
        var hardwareIdentifier = ExtractHardwareIdentifier(devicePath);
        return CreateKeyboardDisplayName(null, isInternal, isBluetooth, hardwareIdentifier);
    }

    private static string? ChooseBestHardwareName(string? hidProductName, string? pnpDisplayName)
    {
        if (!string.IsNullOrWhiteSpace(hidProductName) && !IsGenericKeyboardName(hidProductName))
        {
            return hidProductName;
        }

        if (!string.IsNullOrWhiteSpace(pnpDisplayName) && !IsGenericKeyboardName(pnpDisplayName))
        {
            return pnpDisplayName;
        }

        return hidProductName ?? pnpDisplayName;
    }

    private static string? ReadHidProductString(string devicePath)
    {
        if (string.IsNullOrWhiteSpace(devicePath))
        {
            return null;
        }

        try
        {
            using var handle = CreateFileW(
                devicePath,
                0,
                FILE_SHARE_READ | FILE_SHARE_WRITE,
                IntPtr.Zero,
                OPEN_EXISTING,
                0,
                IntPtr.Zero);
            if (handle.IsInvalid)
            {
                return null;
            }

            var buffer = new StringBuilder(128);
            if (!HidD_GetProductString(handle, buffer, (uint)(buffer.Capacity * sizeof(char))))
            {
                return null;
            }

            var text = buffer.ToString().Trim();
            return string.IsNullOrWhiteSpace(text) ? null : text;
        }
        catch
        {
            return null;
        }
    }

    private static string GetDeviceName(IntPtr device)
    {
        uint size = 0;
        _ = GetRawInputDeviceInfo(device, RIDI_DEVICENAME, null, ref size);
        if (size == 0)
        {
            return device.ToString();
        }

        var builder = new StringBuilder((int)size + 1);
        _ = GetRawInputDeviceInfo(device, RIDI_DEVICENAME, builder, ref size);
        return builder.ToString();
    }

    private static IReadOnlyList<string> ReadPreloadedLayoutIds()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Keyboard Layout\Preload");
        if (key is null)
        {
            return Array.Empty<string>();
        }

        return key.GetValueNames()
            .OrderBy(name => int.TryParse(name, out var order) ? order : int.MaxValue)
            .Select(name => key.GetValue(name) as string)
            .Where(value => TryNormalizeLayoutId(value, out _))
            .Select(value => NormalizeLayoutId(value!))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static Dictionary<string, string> ReadKeyboardLayoutSubstitutes()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Keyboard Layout\Substitutes");
        if (key is null)
        {
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        }

        return key.GetValueNames()
            .Select(name => new { Name = name, Value = key.GetValue(name) as string })
            .Where(entry => TryNormalizeLayoutId(entry.Name, out _) && TryNormalizeLayoutId(entry.Value, out _))
            .ToDictionary(
                entry => NormalizeLayoutId(entry.Name),
                entry => NormalizeLayoutId(entry.Value!),
                StringComparer.OrdinalIgnoreCase);
    }

    private static string? ReadLayoutDisplayName(string layoutId)
    {
        using var key = Registry.LocalMachine.OpenSubKey($@"SYSTEM\CurrentControlSet\Control\Keyboard Layouts\{layoutId}");
        return key?.GetValue("Layout Text") as string;
    }

    private static string ReadLanguageDisplayName(string layoutId)
    {
        if (!uint.TryParse(layoutId, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var numericId))
        {
            return layoutId;
        }

        try
        {
            return CultureInfo.GetCultureInfo((int)(numericId & 0xFFFF)).DisplayName;
        }
        catch (CultureNotFoundException)
        {
            return Localization.Format("unknownLanguage", numericId & 0xFFFF);
        }
    }

    private static string CreateLayoutDisplayName(string languageName, string? layoutName)
    {
        return string.IsNullOrWhiteSpace(layoutName) || layoutName.Equals(languageName, StringComparison.CurrentCultureIgnoreCase)
            ? languageName
            : $"{languageName} — {layoutName}";
    }

    private static bool TryNormalizeLayoutId(string? value, out uint numericId)
    {
        return uint.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out numericId);
    }

    private static string NormalizeLayoutId(string value)
    {
        _ = TryNormalizeLayoutId(value, out var numericId);
        return numericId.ToString("X8");
    }

    private static string ToHexId(IntPtr handle)
    {
        return unchecked((uint)handle.ToInt64()).ToString("X8");
    }

    private static string? TryCreatePnpInstanceId(string rawInputPath)
    {
        var path = rawInputPath.TrimStart('\\', '?');
        var segments = path.Split('#');
        return segments.Length >= 3 ? string.Join("\\", segments.Take(3)) : null;
    }

    private static string? ReadBestPnpDisplayName(string pnpInstanceId)
    {
        if (CM_Locate_DevNodeW(out var deviceInstance, pnpInstanceId, 0) != CR_SUCCESS)
        {
            return null;
        }

        string? fallback = null;
        for (var level = 0; level < 5; level++)
        {
            var friendlyName = ReadDeviceNodeProperty(deviceInstance, CM_DRP_FRIENDLYNAME);
            var deviceDescription = ReadDeviceNodeProperty(deviceInstance, CM_DRP_DEVICEDESC);
            var candidate = friendlyName ?? deviceDescription;
            if (!string.IsNullOrWhiteSpace(candidate))
            {
                fallback ??= candidate;
                if (!IsGenericKeyboardName(candidate))
                {
                    return candidate;
                }
            }

            if (CM_Get_Parent(out deviceInstance, deviceInstance, 0) != CR_SUCCESS)
            {
                break;
            }
        }

        return fallback;
    }

    private static string? ReadDeviceNodeProperty(uint deviceInstance, uint property)
    {
        uint size = 0;
        if (CM_Get_DevNode_Registry_PropertyW(deviceInstance, property, out _, null, ref size, 0) != CR_SUCCESS || size == 0)
        {
            return null;
        }

        var buffer = new StringBuilder((int)(size / sizeof(char)) + 1);
        if (CM_Get_DevNode_Registry_PropertyW(deviceInstance, property, out _, buffer, ref size, 0) != CR_SUCCESS)
        {
            return null;
        }

        var value = buffer.ToString().Trim();
        var separator = value.LastIndexOf(';');
        return separator >= 0 ? value[(separator + 1)..].Trim() : value;
    }

    private static bool IsGenericKeyboardName(string value)
    {
        return value.Contains("HID Keyboard Device", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("HID-compliant keyboard", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("USB Input Device", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("USB Composite Device", StringComparison.OrdinalIgnoreCase) ||
               value.Contains("Bluetooth Low Energy GATT", StringComparison.OrdinalIgnoreCase) ||
               value.Equals("Keyboard Device", StringComparison.OrdinalIgnoreCase);
    }

    private static string CreateKeyboardDisplayName(string? bestName, bool isInternal, bool isBluetooth, string? hardwareIdentifier)
    {
        var kind = isInternal
            ? Localization.Get("internalKeyboard")
            : isBluetooth
                ? Localization.Get("bluetoothKeyboard")
                : Localization.Get("externalKeyboard");

        if (string.IsNullOrWhiteSpace(bestName) || IsGenericKeyboardName(bestName))
        {
            return hardwareIdentifier is null ? kind : $"{kind} ({hardwareIdentifier})";
        }

        if (isInternal)
        {
            return $"{kind} — {bestName}";
        }

        return isBluetooth && !bestName.Contains("Bluetooth", StringComparison.OrdinalIgnoreCase)
            ? $"{bestName} (Bluetooth)"
            : bestName;
    }

    private static string? ExtractHardwareIdentifier(string path)
    {
        var vidMatch = VendorIdRegex().Match(path);
        var pidMatch = ProductIdRegex().Match(path);
        if (!vidMatch.Success || !pidMatch.Success)
        {
            return null;
        }

        return $"VID {vidMatch.Groups[1].Value.ToUpperInvariant()}, PID {pidMatch.Groups[1].Value.ToUpperInvariant()}";
    }
}
