using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace InputSoftware.Core.Input;

public static partial class ControllerDeviceNames
{
    // The virtual controller this app creates via ViGEm always reports as a standard
    // Microsoft Xbox 360 controller (VID_045E/PID_028E). It must be excluded so we never
    // mistake our own output for a physical device the user can pick from.
    private const string VirtualControllerSignature = "vid_045e&pid_028e";

    [GeneratedRegex(@"vid_([0-9a-f]{4}).*ig_\d+", RegexOptions.IgnoreCase)]
    private static partial Regex Xbox360InterfacePattern();

    [DllImport("setupapi.dll")]
    private static extern IntPtr SetupDiGetClassDevs(ref Guid ClassGuid, IntPtr Enumerator, IntPtr hwndParent, uint Flags);
    [DllImport("setupapi.dll")]
    private static extern bool SetupDiEnumDeviceInterfaces(IntPtr DeviceInfoSet, IntPtr DeviceInfoData, ref Guid InterfaceClassGuid, uint MemberIndex, ref SpDeviceInterfaceData DeviceInterfaceData);
    [DllImport("setupapi.dll", CharSet = CharSet.Auto)]
    private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr DeviceInfoSet, ref SpDeviceInterfaceData DeviceInterfaceData, IntPtr DeviceInterfaceDetailData, uint DeviceInterfaceDetailDataSize, ref uint RequiredSize, IntPtr DeviceInfoData);
    [DllImport("setupapi.dll")]
    private static extern bool SetupDiDestroyDeviceInfoList(IntPtr DeviceInfoSet);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct SpDeviceInterfaceData
    {
        public uint cbSize;
        public Guid InterfaceClassGuid;
        public uint Flags;
        public IntPtr Reserved;
    }

    private static readonly Guid HidGuid = new("4D1E55B2-F16F-11CF-88CB-001111000030");
    private const uint DigcfPresent = 0x02;
    private const uint DigcfDeviceInterface = 0x10;

    /// <summary>
    /// Returns the VID (e.g. "3537") of each currently connected physical Xbox-360-compatible
    /// controller, in native enumeration order, excluding this app's own virtual controller.
    /// </summary>
    public static List<string> GetConnectedPhysicalVendorIds()
    {
        var result = new List<string>();
        var hidGuid = HidGuid;
        var hDevInfo = SetupDiGetClassDevs(ref hidGuid, IntPtr.Zero, IntPtr.Zero, DigcfPresent | DigcfDeviceInterface);
        if (hDevInfo == IntPtr.Zero || hDevInfo.ToInt64() == -1) return result;

        try
        {
            uint index = 0;
            while (true)
            {
                var did = new SpDeviceInterfaceData();
                did.cbSize = (uint)Marshal.SizeOf(did);
                if (!SetupDiEnumDeviceInterfaces(hDevInfo, IntPtr.Zero, ref hidGuid, index, ref did)) break;
                index++;

                uint requiredSize = 0;
                SetupDiGetDeviceInterfaceDetail(hDevInfo, ref did, IntPtr.Zero, 0, ref requiredSize, IntPtr.Zero);
                var buffer = Marshal.AllocHGlobal((int)requiredSize);
                try
                {
                    Marshal.WriteInt32(buffer, Environment.Is64BitProcess ? 8 : 6);
                    if (SetupDiGetDeviceInterfaceDetail(hDevInfo, ref did, buffer, requiredSize, ref requiredSize, IntPtr.Zero))
                    {
                        var path = Marshal.PtrToStringAuto(IntPtr.Add(buffer, 4)) ?? "";
                        if (path.Contains(VirtualControllerSignature, StringComparison.OrdinalIgnoreCase)) continue;

                        var match = Xbox360InterfacePattern().Match(path);
                        if (match.Success) result.Add(match.Groups[1].Value.ToUpperInvariant());
                    }
                }
                finally
                {
                    Marshal.FreeHGlobal(buffer);
                }
            }
        }
        finally
        {
            SetupDiDestroyDeviceInfoList(hDevInfo);
        }

        return result;
    }

    public static string NameForVendorId(string vendorId) => vendorId switch
    {
        "3537" => "GameSir Nova Lite 2",
        _ => $"Controle (ID {vendorId})",
    };
}
