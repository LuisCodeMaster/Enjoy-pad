param(
    [string]$Match = 'vid_3537&pid_1040&mi_02',
    [Parameter(Mandatory=$true)][byte[]]$Payload,
    [int]$ReadTimeoutMs = 1500,
    [int]$ReadAttempts = 3
)

Add-Type -Namespace Native -Name Hid -MemberDefinition @"
[DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Auto)]
public static extern IntPtr CreateFile(string lpFileName, uint dwDesiredAccess, uint dwShareMode, IntPtr lpSecurityAttributes, uint dwCreationDisposition, uint dwFlagsAndAttributes, IntPtr hTemplateFile);
[DllImport("setupapi.dll")]
public static extern IntPtr SetupDiGetClassDevs(ref Guid ClassGuid, IntPtr Enumerator, IntPtr hwndParent, uint Flags);
[DllImport("setupapi.dll")]
public static extern bool SetupDiEnumDeviceInterfaces(IntPtr DeviceInfoSet, IntPtr DeviceInfoData, ref Guid InterfaceClassGuid, uint MemberIndex, ref SP_DEVICE_INTERFACE_DATA DeviceInterfaceData);
[DllImport("setupapi.dll", CharSet = CharSet.Auto)]
public static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr DeviceInfoSet, ref SP_DEVICE_INTERFACE_DATA DeviceInterfaceData, IntPtr DeviceInterfaceDetailData, uint DeviceInterfaceDetailDataSize, ref uint RequiredSize, IntPtr DeviceInfoData);
[DllImport("setupapi.dll")]
public static extern bool SetupDiDestroyDeviceInfoList(IntPtr DeviceInfoSet);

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

$rawHandle = [Native.Hid]::CreateFile($foundPath, $GENERIC_READ -bor $GENERIC_WRITE, 0x3, [IntPtr]::Zero, $OPEN_EXISTING, $FILE_FLAG_OVERLAPPED, [IntPtr]::Zero)
if ($rawHandle.ToInt64() -eq -1) { Write-Error "Nao foi possivel abrir o dispositivo (ocupado?)"; exit 1 }

$safeHandle = New-Object Microsoft.Win32.SafeHandles.SafeFileHandle($rawHandle, $true)
$fs = New-Object System.IO.FileStream($safeHandle, [System.IO.FileAccess]::ReadWrite, 65, $true)

$outBuf = New-Object byte[] 65
for ($i = 0; $i -lt $Payload.Length -and $i -lt 65; $i++) { $outBuf[$i] = $Payload[$i] }
Write-Output ("ENVIANDO: " + (($outBuf | ForEach-Object { $_.ToString("X2") }) -join ' '))

try {
    $cts = New-Object System.Threading.CancellationTokenSource(2000)
    $writeTask = $fs.WriteAsync($outBuf, 0, 65, $cts.Token)
    $writeTask.GetAwaiter().GetResult() | Out-Null
    Write-Output "Write OK"
} catch {
    Write-Output "Write falhou/timeout: $($_.Exception.Message)"
}

$got = 0
for ($a = 0; $a -lt $ReadAttempts; $a++) {
    $inBuf = New-Object byte[] 65
    try {
        $cts2 = New-Object System.Threading.CancellationTokenSource($ReadTimeoutMs)
        $readTask = $fs.ReadAsync($inBuf, 0, 65, $cts2.Token)
        $n = $readTask.GetAwaiter().GetResult()
        if ($n -gt 0) {
            $got++
            $hex = ($inBuf[0..([math]::Max(0,$n-1))] | ForEach-Object { $_.ToString("X2") }) -join ' '
            Write-Output ("RESPOSTA #$got ($n bytes): $hex")
        }
    } catch [System.OperationCanceledException] {
        # sem resposta dentro do timeout, tenta de novo
    } catch {
        Write-Output "Erro na leitura: $($_.Exception.Message)"
        break
    }
}
if ($got -eq 0) { Write-Output "Nenhuma resposta recebida." }

$fs.Dispose()
