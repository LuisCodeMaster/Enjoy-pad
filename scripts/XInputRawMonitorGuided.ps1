Start-Transcript -Path "$PSScriptRoot\xinput_log.txt" -Force | Out-Null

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

function Read-ButtonsFor([string]$label, [int]$seconds) {
    Write-Output ""
    Write-Output ">>> Prepare para pressionar '$label'..."
    Start-Sleep -Seconds 2
    Write-Output ">>> AGORA pressione e SEGURE '$label' ($seconds segundos)..."
    $maxButtons = 0
    $sw = [System.Diagnostics.Stopwatch]::StartNew()
    while ($sw.Elapsed.TotalSeconds -lt $seconds) {
        $state = New-Object Native.XInput+XINPUT_STATE
        [Native.XInput]::XInputGetState($slot, [ref]$state) | Out-Null
        if ($state.Gamepad.wButtons -ne 0) { $maxButtons = $state.Gamepad.wButtons }
        Start-Sleep -Milliseconds 20
    }
    $bin = [Convert]::ToString($maxButtons, 2).PadLeft(16, '0')
    Write-Output ("    Resultado para '$label': 0x{0:X4}  ({1})" -f $maxButtons, $bin)
}

Read-ButtonsFor "A (so para conferir que esta funcionando)" 4
Read-ButtonsFor "M (o botao M, perto do logo GameSir)" 4
Read-ButtonsFor "O OUTRO botao pequeno (o oval, abaixo do logo)" 4
Write-Output ""
Write-Output "Fim. Pode fechar esta janela."
Stop-Transcript | Out-Null
Start-Sleep -Seconds 3
