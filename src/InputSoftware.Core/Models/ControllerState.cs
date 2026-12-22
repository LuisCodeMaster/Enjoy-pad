namespace InputSoftware.Core.Models;

public sealed class ControllerState
{
    public HashSet<ControllerButton> PressedButtons { get; } = [];

    public short LeftStickX { get; set; }
    public short LeftStickY { get; set; }
    public short RightStickX { get; set; }
    public short RightStickY { get; set; }
    public byte LeftTrigger { get; set; }
    public byte RightTrigger { get; set; }

    public bool IsPressed(ControllerButton button) => PressedButtons.Contains(button);
}
