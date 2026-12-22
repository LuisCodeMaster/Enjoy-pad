param(
    [int]$DurationSeconds = 90,
    [string]$Match = 'vid_3537&pid_1040&mi_02'
)

Add-Type -Namespace Native -Name Hid -MemberDefinition @"
[DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
public static extern IntPtr CreateFile(string lpFileName, uint dwDesiredAccess, uint dwShareMode, IntPtr lpSecurityAttributes, uint dwCreationDisposition, uint dwFlagsAndAttributes, IntPtr hTemplateFile);
[DllImport("kernel32.dll")]
public static extern bool CloseHandle(IntPtr hObject);
[DllImport("kernel32.dll", SetLastError = true)]
public static extern IntPtr CreateEvent(IntPtr lpEventAttributes, bool bManualReset, bool bInitialState, string lpName);
[DllImport("kernel32.dll", SetLastError = true)]
public static extern bool ReadFile(IntPtr hFile, byte[] lpBuffer, uint nNumberOfBytesToRead, out uint lpNumberOfBytesRead, ref NativeOverlapped lpOverlapped);
[DllImport("kernel32.dll", SetLastError = true)]
public static extern uint WaitForSingleObject(IntPtr hHandle, uint dwMilliseconds);
[DllImport("kernel32.dll", SetLastError = true)]
public static extern bool GetOverlappedResult(IntPtr hFile, ref NativeOverlapped lpOverlapped, out uint lpNumberOfBytesTransferred, bool bWait);
[DllImport("kernel32.dll", SetLastError = true)]
public static extern bool CancelIo(IntPtr hFile);
[DllImport("kernel32.dll")]
public static extern bool ResetEvent(IntPtr hEvent);
[DllImport("setupapi.dll")]
public static extern IntPtr SetupDiGetClassDevs(ref Guid ClassGuid, IntPtr Enumerator, IntPtr hwndParent, uint Flags);
[DllImport("setupapi.dll")]
public static extern bool SetupDiEnumDeviceInterfaces(IntPtr DeviceInfoSet, IntPtr DeviceInfoData, ref Guid InterfaceClassGuid, uint MemberIndex, ref SP_DEVICE_INTERFACE_DATA DeviceInterfaceData);
[DllImport("setupapi.dll", CharSet = CharSet.Auto)]
public static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr DeviceInfoSet, ref SP_DEVICE_INTERFACE_DATA DeviceInterfaceData, IntPtr DeviceInterfaceDetailData, uint DeviceInterfaceDetailDataSize, ref uint RequiredSize, IntPtr DeviceInfoData);
[DllImport("setupapi.dll")]
public static extern bool SetupDiDestroyDeviceInfoList(IntPtr DeviceInfoSet);

[StructLayout(LayoutKind.Sequential)]
public struct NativeOverlapped {
    public IntPtr Internal;
    public IntPtr InternalHigh;
    public int OffsetLow;
    public int OffsetHigh;
    public IntPtr EventHandle;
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
$FILE_FLAG_OVERLAPPED = [Convert]::ToUInt32("40000000", 16)
$OPEN_EXISTING = 3

$hDevInfo = [Native.Hid]::SetupDiGetClassDevs([ref]$GUID_DEVINTERFACE_HID, [IntPtr]::Zero, [IntPtr]::Zero, $DIGCF_PRESENT -bor $DIGCF_DEVICEINTERFACE)
$foundPath = $null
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
    [System.Runtime.InteropServices.Marshal]::WriteInt32($buffer, 8)
    $ok2 = [Native.Hid]::SetupDiGetDeviceInterfaceDetail($hDevInfo, [ref]$did, $buffer, $requiredSize, [ref]$requiredSize, [IntPtr]::Zero)
    if ($ok2) {
        $path = [System.Runtime.InteropServices.Marshal]::PtrToStringAuto([IntPtr]($buffer.ToInt64() + 4))
        if ($path -match [regex]::Escape($Match)) { $foundPath = $path }
    }
    [System.Runtime.InteropServices.Marshal]::FreeHGlobal($buffer)
}
[Native.Hid]::SetupDiDestroyDeviceInfoList($hDevInfo) | Out-Null

if (-not $foundPath) { Write-Error "Interface nao encontrada: $Match"; exit 1 }
Write-Output "Monitorando: $foundPath"
Write-Output "Duracao: $DurationSeconds s. Mexa no controle agora (troque modo, segure combos M1/M2, replugue, etc)."

$h = [Native.Hid]::CreateFile($foundPath, $GENERIC_READ -bor $GENERIC_WRITE, 0x3, [IntPtr]::Zero, $OPEN_EXISTING, $FILE_FLAG_OVERLAPPED, [IntPtr]::Zero)
if ($h.ToInt64() -eq -1) { Write-Error "Nao foi possivel abrir o dispositivo (ocupado?)"; exit 1 }

$evt = [Native.Hid]::CreateEvent([IntPtr]::Zero, $true, $false, $null)
$sw = [System.Diagnostics.Stopwatch]::StartNew()
$reportCount = 0

while ($sw.Elapsed.TotalSeconds -lt $DurationSeconds) {
    $buf = New-Object byte[] 65
    $ov = New-Object Native.Hid+NativeOverlapped
    $ov.EventHandle = $evt
    [Native.Hid]::ResetEvent($evt) | Out-Null
    [uint32]$bytesRead = 0
    $ok = [Native.Hid]::ReadFile($h, $buf, 65, [ref]$bytesRead, [ref]$ov)
    $waitResult = [Native.Hid]::WaitForSingleObject($evt, 1000)
    if ($waitResult -eq 0) {
        [Native.Hid]::GetOverlappedResult($h, [ref]$ov, [ref]$bytesRead, $true) | Out-Null
        if ($bytesRead -gt 0) {
            $reportCount++
            $hex = ($buf[0..([math]::Max(0,$bytesRead-1))] | ForEach-Object { $_.ToString("X2") }) -join ' '
            Write-Output ("[{0:0.0}s] #{1} ({2} bytes): {3}" -f $sw.Elapsed.TotalSeconds, $reportCount, $bytesRead, $hex)
        }
    } else {
        [Native.Hid]::CancelIo($h) | Out-Null
    }
}

[Native.Hid]::CloseHandle($h) | Out-Null
Write-Output "Fim. Total de relatorios capturados: $reportCount"
