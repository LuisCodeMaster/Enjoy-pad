namespace InputSoftware.Core.Models;

public sealed class Macro
{
    public string Name { get; set; } = "Macro";
    public List<MacroStep> Steps { get; set; } = [];
    public bool Repeat { get; set; }
}
