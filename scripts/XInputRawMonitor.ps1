param([int]$DurationSeconds = 25)

Add-Type -Namespace Native -Name XInput -MemberDefinition @"
[StructLayout(LayoutKind.Sequential)]
public struct XINPUT_GAMEPAD {
    public ushort wButtons;
    public byte bLeftTrigger;
    public byte bRightTrigger;
    public short sThumbLX;
    public short sThumbLY;
    public short sThumbRX;
    public short sThumbRY;
}
[StructLayout(LayoutKind.Sequential)]
public struct XINPUT_STATE {
    public uint dwPacketNumber;
    public XINPUT_GAMEPAD Gamepad;
}
[DllImport("xinput1_4.dll")]
public static extern int XInputGetState(uint dwUserIndex, out XINPUT_STATE pState);
"@

$slot = -1
for ($i = 0; $i -lt 4; $i++) {
    $s = New-Object Native.XInput+XINPUT_STATE
    if ([Native.XInput]::XInputGetState($i, [ref]$s) -eq 0) { $slot = $i; break }
}
if ($slot -eq -1) { Write-Error "Nenhum controle XInput encontrado."; exit 1 }
Write-Output "Usando slot $slot. Pressione os botoes M1 e M2 (e outros, pra comparar) durante $DurationSeconds segundos."

$lastButtons = -1
$sw = [System.Diagnostics.Stopwatch]::StartNew()
while ($sw.Elapsed.TotalSeconds -lt $DurationSeconds) {
    $state = New-Object Native.XInput+XINPUT_STATE
    [Native.XInput]::XInputGetState($slot, [ref]$state) | Out-Null
    $buttons = $state.Gamepad.wButtons
    if ($buttons -ne $lastButtons) {
        $bin = [Convert]::ToString($buttons, 2).PadLeft(16, '0')
        Write-Output ("[{0:0.0}s] wButtons = 0x{1:X4}  ({2})" -f $sw.Elapsed.TotalSeconds, $buttons, $bin)
        $lastButtons = $buttons
    }
    Start-Sleep -Milliseconds 30
}
Write-Output "Fim."
