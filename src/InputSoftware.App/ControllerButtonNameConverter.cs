using System.Globalization;
using System.Windows.Data;
using InputSoftware.Core.Models;

namespace InputSoftware.App;

public sealed class ControllerButtonNameConverter : IValueConverter
{
    private static readonly Dictionary<ControllerButton, string> Names = new()
    {
        [ControllerButton.None] = "Nenhum",
        [ControllerButton.A] = "A",
        [ControllerButton.B] = "B",
        [ControllerButton.X] = "X",
        [ControllerButton.Y] = "Y",
        [ControllerButton.LeftShoulder] = "LB",
        [ControllerButton.RightShoulder] = "RB",
        [ControllerButton.LeftTrigger] = "Gatilho Esquerdo (LT)",
        [ControllerButton.RightTrigger] = "Gatilho Direito (RT)",
        [ControllerButton.Back] = "Voltar",
        [ControllerButton.Start] = "Menu",
        [ControllerButton.LeftThumb] = "Clique do Manche Esquerdo",
        [ControllerButton.RightThumb] = "Clique do Manche Direito",
        [ControllerButton.DPadUp] = "Direcional ↑",
        [ControllerButton.DPadDown] = "Direcional ↓",
        [ControllerButton.DPadLeft] = "Direcional ←",
        [ControllerButton.DPadRight] = "Direcional →",
    };

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is ControllerButton button && Names.TryGetValue(button, out var name) ? name : value?.ToString() ?? "";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
