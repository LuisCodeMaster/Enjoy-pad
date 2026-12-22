using InputSoftware.Core.Models;

namespace InputSoftware.Core.Engine;

public sealed class RemapEngine
{
    private readonly Dictionary<ControllerButton, MacroPlayer> _activeMacros = new();
    private readonly HashSet<ControllerButton> _previouslyPressed = [];

    public ControllerState Transform(ControllerState raw, Profile profile)
    {
        var output = new ControllerState
        {
            LeftTrigger = ApplyCurve(raw.LeftTrigger, profile.TriggerCurveExponent),
            RightTrigger = ApplyCurve(raw.RightTrigger, profile.TriggerCurveExponent),
        };

        (output.LeftStickX, output.LeftStickY) = ApplyStick(raw.LeftStickX, raw.LeftStickY, profile.LeftStick);
        (output.RightStickX, output.RightStickY) = ApplyStick(raw.RightStickX, raw.RightStickY, profile.RightStick);

        foreach (var physicalButton in raw.PressedButtons)
        {
            var justPressed = !_previouslyPressed.Contains(physicalButton);

            if (profile.Macros.TryGetValue(physicalButton, out var macro))
            {
                if (justPressed && !_activeMacros.ContainsKey(physicalButton))
                    _activeMacros[physicalButton] = new MacroPlayer(macro);
            }
            else
            {
                output.PressedButtons.Add(profile.Resolve(physicalButton));
            }
        }

        foreach (var (trigger, player) in _activeMacros.ToList())
        {
            player.Advance(DateTime.UtcNow, output.PressedButtons);
            if (player.IsFinished) _activeMacros.Remove(trigger);
        }

        _previouslyPressed.Clear();
        foreach (var b in raw.PressedButtons) _previouslyPressed.Add(b);

        return output;
    }

    private static byte ApplyCurve(byte value, double exponent)
    {
        if (exponent == 1.0) return value;
        var normalized = value / 255.0;
        var curved = Math.Pow(normalized, exponent);
        return (byte)Math.Clamp(curved * 255.0, 0, 255);
    }

    private static (short x, short y) ApplyStick(short rawX, short rawY, StickSettings settings)
    {
        const double max = 32767.0;
        var x = rawX / max;
        var y = rawY / max;

        var magnitude = Math.Sqrt(x * x + y * y);
        if (magnitude < settings.Deadzone)
            return (0, 0);

        var scale = (magnitude - settings.Deadzone) / (1.0 - settings.Deadzone);
        scale = Math.Pow(Math.Clamp(scale, 0, 1), settings.CurveExponent);

        var normX = magnitude > 0 ? x / magnitude : 0;
        var normY = magnitude > 0 ? y / magnitude : 0;

        var outX = normX * scale;
        var outY = normY * scale;

        if (settings.InvertX) outX = -outX;
        if (settings.InvertY) outY = -outY;

        return (
            (short)Math.Clamp(outX * max, short.MinValue, short.MaxValue),
            (short)Math.Clamp(outY * max, short.MinValue, short.MaxValue));
    }
}
