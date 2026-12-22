namespace InputSoftware.Core.Models;

public sealed class MacroStep
{
    public ControllerButton Button { get; set; }
    public int HoldMs { get; set; } = 40;
    public int DelayAfterMs { get; set; } = 40;
}
