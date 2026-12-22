Add-Type -Namespace Native -Name Hid -MemberDefinition @"
[DllImport("hid.dll")]
public static extern bool HidD_GetAttributes(IntPtr HidDeviceObject, out HIDD_ATTRIBUTES Attributes);
[DllImport("hid.dll")]
public static extern bool HidD_GetPreparsedData(IntPtr HidDeviceObject, out IntPtr PreparsedData);
[DllImport("hid.dll")]
public static extern bool HidD_FreePreparsedData(IntPtr PreparsedData);
[DllImport("hid.dll")]
public static extern int HidP_GetCaps(IntPtr PreparsedData, out HIDP_CAPS Capabilities);
[DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
public static extern IntPtr CreateFile(string lpFileName, uint dwDesiredAccess, uint dwShareMode, IntPtr lpSecurityAttributes, uint dwCreationDisposition, uint dwFlagsAndAttributes, IntPtr hTemplateFile);
[DllImport("kernel32.dll")]
public static extern bool CloseHandle(IntPtr hObject);
[DllImport("setupapi.dll")]
public static extern IntPtr SetupDiGetClassDevs(ref Guid ClassGuid, IntPtr Enumerator, IntPtr hwndParent, uint Flags);
[DllImport("setupapi.dll")]
public static extern bool SetupDiEnumDeviceInterfaces(IntPtr DeviceInfoSet, IntPtr DeviceInfoData, ref Guid InterfaceClassGuid, uint MemberIndex, ref SP_DEVICE_INTERFACE_DATA DeviceInterfaceData);
[DllImport("setupapi.dll", CharSet = CharSet.Auto)]
public static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr DeviceInfoSet, ref SP_DEVICE_INTERFACE_DATA DeviceInterfaceData, IntPtr DeviceInterfaceDetailData, uint DeviceInterfaceDetailDataSize, ref uint RequiredSize, IntPtr DeviceInfoData);
[DllImport("setupapi.dll")]
public static extern bool SetupDiDestroyDeviceInfoList(IntPtr DeviceInfoSet);

[StructLayout(LayoutKind.Sequential)]
public struct HIDD_ATTRIBUTES { public int Size; public ushort VendorID; public ushort ProductID; public ushort VersionNumber; }

[StructLayout(LayoutKind.Sequential)]
public struct HIDP_CAPS {
    public short Usage;
    public short UsagePage;
    public short InputReportByteLength;
    public short OutputReportByteLength;
    public short FeatureReportByteLength;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst=17)] public short[] Reserved;
    public short NumberLinkCollectionNodes;
    public short NumberInputButtonCaps;
    public short NumberInputValueCaps;
    public short NumberInputDataIndices;
    public short NumberOutputButtonCaps;
    public short NumberOutputValueCaps;
    public short NumberOutputDataIndices;
    public short NumberFeatureButtonCaps;
    public short NumberFeatureValueCaps;
    public short NumberFeatureDataIndices;
}

[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
public struct SP_DEVICE_INTERFACE_DATA {
    public uint cbSize;
    public Guid InterfaceClassGuid;
    public uint Flags;
    public IntPtr Reserved;
}
"@

$GUID_DEVINTERFACE_HID = [Guid]"4D1E55B2-F16F-11CF-88CB-001111000030"
$DIGCF_PRESENT = 0x02
$DIGCF_DEVICEINTERFACE = 0x10
$GENERIC_READ = [Convert]::ToUInt32("80000000", 16)
$GENERIC_WRITE = [Convert]::ToUInt32("40000000", 16)
$FILE_SHARE_READ = 0x1
$FILE_SHARE_WRITE = 0x2
$OPEN_EXISTING = 3

$hDevInfo = [Native.Hid]::SetupDiGetClassDevs([ref]$GUID_DEVINTERFACE_HID, [IntPtr]::Zero, [IntPtr]::Zero, $DIGCF_PRESENT -bor $DIGCF_DEVICEINTERFACE)

$index = 0
while ($true) {
    $did = New-Object Native.Hid+SP_DEVICE_INTERFACE_DATA
    $did.cbSize = [System.Runtime.InteropServices.Marshal]::SizeOf($did)
    $ok = [Native.Hid]::SetupDiEnumDeviceInterfaces($hDevInfo, [IntPtr]::Zero, [ref]$GUID_DEVINTERFACE_HID, $index, [ref]$did)
    if (-not $ok) { break }
    $index++

    [uint32]$requiredSize = 0
    [Native.Hid]::SetupDiGetDeviceInterfaceDetail($hDevInfo, [ref]$did, [IntPtr]::Zero, 0, [ref]$requiredSize, [IntPtr]::Zero) | Out-Null
    $buffer = [System.Runtime.InteropServices.Marshal]::AllocHGlobal($requiredSize)
    if ([IntPtr]::Size -eq 8) { [System.Runtime.InteropServices.Marshal]::WriteInt32($buffer, 8) } else { [System.Runtime.InteropServices.Marshal]::WriteInt32($buffer, 4 + 2) }
    $ok2 = [Native.Hid]::SetupDiGetDeviceInterfaceDetail($hDevInfo, [ref]$did, $buffer, $requiredSize, [ref]$requiredSize, [IntPtr]::Zero)
    if ($ok2) {
        $path = [System.Runtime.InteropServices.Marshal]::PtrToStringAuto([IntPtr]($buffer.ToInt64() + 4))
        if ($path -match 'vid_3537&pid_1040|vid_30fa&pid_1040') {
            $h = [Native.Hid]::CreateFile($path, $GENERIC_READ -bor $GENERIC_WRITE, $FILE_SHARE_READ -bor $FILE_SHARE_WRITE, [IntPtr]::Zero, $OPEN_EXISTING, 0, [IntPtr]::Zero)
            if ($h.ToInt64() -ne -1) {
                $attr = New-Object Native.Hid+HIDD_ATTRIBUTES
                $attr.Size = [System.Runtime.InteropServices.Marshal]::SizeOf($attr)
                [Native.Hid]::HidD_GetAttributes($h, [ref]$attr) | Out-Null
                $pp = [IntPtr]::Zero
                if ([Native.Hid]::HidD_GetPreparsedData($h, [ref]$pp)) {
                    $caps = New-Object Native.Hid+HIDP_CAPS
                    [Native.Hid]::HidP_GetCaps($pp, [ref]$caps) | Out-Null
                    Write-Output "PATH: $path"
                    Write-Output ("  VID={0:X4} PID={1:X4} UsagePage={2:X4} Usage={3:X4} InLen={4} OutLen={5} FeatLen={6}" -f $attr.VendorID, $attr.ProductID, $caps.UsagePage, $caps.Usage, $caps.InputReportByteLength, $caps.OutputReportByteLength, $caps.FeatureReportByteLength)
                    [Native.Hid]::HidD_FreePreparsedData($pp) | Out-Null
                } else {
                    Write-Output "PATH: $path -- could not get preparsed data (maybe busy)"
                }
                [Native.Hid]::CloseHandle($h) | Out-Null
            } else {
                Write-Output "PATH: $path -- could not open (busy/exclusive)"
            }
        }
    }
    [System.Runtime.InteropServices.Marshal]::FreeHGlobal($buffer)
}
[Native.Hid]::SetupDiDestroyDeviceInfoList($hDevInfo) | Out-Null
