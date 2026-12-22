namespace InputSoftware.Core.Models;

public sealed class Profile
{
    public string Name { get; set; } = "Default";

    /// <summary>Maps a physical button to the button it should act as. Identity mapping means no remap.</summary>
    public Dictionary<ControllerButton, ControllerButton> ButtonMap { get; set; } = new();

    public StickSettings LeftStick { get; set; } = new();
    public StickSettings RightStick { get; set; } = new();

    /// <summary>Exponent applied to trigger pull (1 = linear).</summary>
    public double TriggerCurveExponent { get; set; } = 1.0;

    /// <summary>Multiplier applied to the vibration a game sends (0 = off, 1 = normal, 2 = double).</summary>
    public double VibrationIntensity { get; set; } = 1.0;

    /// <summary>Buttons that, when pressed, play a macro instead of (or alongside) their normal mapping.</summary>
    public Dictionary<ControllerButton, Macro> Macros { get; set; } = new();

    public ControllerButton Resolve(ControllerButton physical)
        => ButtonMap.TryGetValue(physical, out var mapped) ? mapped : physical;
}
