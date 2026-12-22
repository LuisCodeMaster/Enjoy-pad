namespace InputSoftware.Core.Models;

public sealed class StickSettings
{
    /// <summary>Fraction (0 to 0.9) of the stick range ignored around center.</summary>
    public double Deadzone { get; set; } = 0.08;

    /// <summary>Response curve exponent. 1 = linear, &gt;1 = softer near center, &lt;1 = more sensitive near center.</summary>
    public double CurveExponent { get; set; } = 1.0;

    public bool InvertX { get; set; }
    public bool InvertY { get; set; }
}
