using System.Linq;
using InputSoftware.Core.Engine;
using InputSoftware.Core.Input;
using InputSoftware.Core.Models;
using InputSoftware.Core.Output;

namespace InputSoftware.Core;

public sealed class ControllerService : IDisposable
{
    private readonly XInputReader _reader = new();
    private readonly RemapEngine _engine = new();
    private VirtualXbox360Output? _output;
    private CancellationTokenSource? _cts;
    private Task? _loopTask;
    private bool _isConnected = true;

    public int? ControllerSlot { get; private set; }
    public int? VirtualSlot { get; private set; }
    public int? PreferredSlot { get; set; }
    public Profile ActiveProfile { get; set; } = new();
    public event Action<ControllerState>? RawStateUpdated;
    public event Action<bool>? ConnectionChanged;

    public bool Start()
    {
        var connected = XInputReader.GetConnectedSlots();
        ControllerSlot = PreferredSlot is not null && connected.Contains(PreferredSlot.Value)
            ? PreferredSlot
            : connected.Count > 0 ? connected[0] : null;
        if (ControllerSlot is null) return false;

        _isConnected = true;
        _output = new VirtualXbox360Output();
        _output.VibrationReceived += OnVibrationReceived;

        // The virtual controller we just connected also shows up as an XInput device.
        // Diff the slot list before/after so we can tell it apart from real hardware later.
        var afterVirtual = XInputReader.GetConnectedSlots();
        VirtualSlot = afterVirtual.Except(connected).FirstOrDefault(-1);
        if (VirtualSlot == -1) VirtualSlot = null;

        _cts = new CancellationTokenSource();
        _loopTask = Task.Run(() => RunLoop(_cts.Token));
        return true;
    }

    public void Stop()
    {
        _cts?.Cancel();
        try { _loopTask?.Wait(1000); } catch (AggregateException) { /* task observed cancellation */ }
        if (ControllerSlot is not null) XInputReader.SetVibration(ControllerSlot.Value, 0, 0);
        if (_output is not null) _output.VibrationReceived -= OnVibrationReceived;
        _output?.Dispose();
        _output = null;
        VirtualSlot = null;
    }

    private void RunLoop(CancellationToken token)
    {
        if (ControllerSlot is null) return;

        while (!token.IsCancellationRequested)
        {
            var slot = ControllerSlot!.Value;
            var read = _reader.TryReadRaw(slot, out var raw);

            if (read)
            {
                if (!_isConnected)
                {
                    _isConnected = true;
                    ConnectionChanged?.Invoke(true);
                }

                RawStateUpdated?.Invoke(raw);
                var mapped = _engine.Transform(raw, ActiveProfile);
                _output?.Apply(mapped);
            }
            else if (_isConnected)
            {
                // Physical controller dropped. Keep polling the same XInput slot it was on:
                // a rescan across all slots would risk latching onto our own virtual
                // controller, which is always "connected" and would never report back.
                _isConnected = false;
                ConnectionChanged?.Invoke(false);
            }

            Thread.Sleep(4);
        }
    }

    private void OnVibrationReceived(byte largeMotor, byte smallMotor)
    {
        if (ControllerSlot is null) return;

        var intensity = Math.Clamp(ActiveProfile.VibrationIntensity, 0, 2);
        var left = (ushort)Math.Clamp(largeMotor * 257.0 * intensity, 0, 65535);
        var right = (ushort)Math.Clamp(smallMotor * 257.0 * intensity, 0, 65535);
        XInputReader.SetVibration(ControllerSlot.Value, left, right);
    }

    public void Dispose() => Stop();
}
