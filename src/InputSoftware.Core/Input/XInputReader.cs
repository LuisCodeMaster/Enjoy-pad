using System.Runtime.InteropServices;
using InputSoftware.Core.Models;

namespace InputSoftware.Core.Input;

public sealed class XInputReader
{
    private const int ErrorSuccess = 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct XInputGamepad
    {
        public ushort wButtons;
        public byte bLeftTrigger;
        public byte bRightTrigger;
        public short sThumbLX;
        public short sThumbLY;
        public short sThumbRX;
        public short sThumbRY;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct XInputState
    {
        public uint dwPacketNumber;
        public XInputGamepad Gamepad;
    }

    [DllImport("xinput1_4.dll")]
    private static extern int XInputGetState(uint dwUserIndex, out XInputState pState);

    [StructLayout(LayoutKind.Sequential)]
    private struct XInputVibration
    {
        public ushort wLeftMotorSpeed;
        public ushort wRightMotorSpeed;
    }

    [DllImport("xinput1_4.dll")]
    private static extern int XInputSetState(uint dwUserIndex, ref XInputVibration pVibration);

    /// <summary>Sets the rumble motors on a physical XInput controller (0-65535 each).</summary>
    public static void SetVibration(int userIndex, ushort leftMotor, ushort rightMotor)
    {
        var vibration = new XInputVibration { wLeftMotorSpeed = leftMotor, wRightMotorSpeed = rightMotor };
        XInputSetState((uint)userIndex, ref vibration);
    }

    [Flags]
    private enum Buttons : ushort
    {
        DPadUp = 0x0001,
        DPadDown = 0x0002,
        DPadLeft = 0x0004,
        DPadRight = 0x0008,
        Start = 0x0010,
        Back = 0x0020,
        LeftThumb = 0x0040,
        RightThumb = 0x0080,
        LeftShoulder = 0x0100,
        RightShoulder = 0x0200,
        A = 0x1000,
        B = 0x2000,
        X = 0x4000,
        Y = 0x8000,
    }

    /// <summary>Tries to find the first connected XInput controller slot (0-3).</summary>
    public static int? FindFirstConnectedSlot()
    {
        for (uint i = 0; i < 4; i++)
        {
            if (XInputGetState(i, out _) == ErrorSuccess) return (int)i;
        }
        return null;
    }

    /// <summary>Lists every currently connected XInput slot (0-3).</summary>
    public static List<int> GetConnectedSlots()
    {
        var slots = new List<int>();
        for (uint i = 0; i < 4; i++)
        {
            if (XInputGetState(i, out _) == ErrorSuccess) slots.Add((int)i);
        }
        return slots;
    }

    public bool TryReadRaw(int userIndex, out ControllerState state)
    {
        state = new ControllerState();
        var result = XInputGetState((uint)userIndex, out var raw);
        if (result != ErrorSuccess) return false;

        var buttons = (Buttons)raw.Gamepad.wButtons;
        AddIfSet(state, buttons, Buttons.A, ControllerButton.A);
        AddIfSet(state, buttons, Buttons.B, ControllerButton.B);
        AddIfSet(state, buttons, Buttons.X, ControllerButton.X);
        AddIfSet(state, buttons, Buttons.Y, ControllerButton.Y);
        AddIfSet(state, buttons, Buttons.LeftShoulder, ControllerButton.LeftShoulder);
        AddIfSet(state, buttons, Buttons.RightShoulder, ControllerButton.RightShoulder);
        AddIfSet(state, buttons, Buttons.Back, ControllerButton.Back);
        AddIfSet(state, buttons, Buttons.Start, ControllerButton.Start);
        AddIfSet(state, buttons, Buttons.LeftThumb, ControllerButton.LeftThumb);
        AddIfSet(state, buttons, Buttons.RightThumb, ControllerButton.RightThumb);
        AddIfSet(state, buttons, Buttons.DPadUp, ControllerButton.DPadUp);
        AddIfSet(state, buttons, Buttons.DPadDown, ControllerButton.DPadDown);
        AddIfSet(state, buttons, Buttons.DPadLeft, ControllerButton.DPadLeft);
        AddIfSet(state, buttons, Buttons.DPadRight, ControllerButton.DPadRight);

        state.LeftStickX = raw.Gamepad.sThumbLX;
        state.LeftStickY = raw.Gamepad.sThumbLY;
        state.RightStickX = raw.Gamepad.sThumbRX;
        state.RightStickY = raw.Gamepad.sThumbRY;
        state.LeftTrigger = raw.Gamepad.bLeftTrigger;
        state.RightTrigger = raw.Gamepad.bRightTrigger;

        if (state.LeftTrigger > 30) state.PressedButtons.Add(ControllerButton.LeftTrigger);
        if (state.RightTrigger > 30) state.PressedButtons.Add(ControllerButton.RightTrigger);

        return true;
    }

    private static void AddIfSet(ControllerState state, Buttons value, Buttons flag, ControllerButton button)
    {
        if ((value & flag) != 0) state.PressedButtons.Add(button);
    }
}
