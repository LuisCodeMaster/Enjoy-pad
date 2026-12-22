using System.Globalization;
using System.Windows.Data;
using InputSoftware.Core.Models;

namespace InputSoftware.App;

public sealed class ControllerButtonDescriptionConverter : IValueConverter
{
    private static readonly Dictionary<ControllerButton, string> Descriptions = new()
    {
        [ControllerButton.A] = "Ação principal: pular, confirmar ou interagir",
        [ControllerButton.B] = "Cancelar, voltar ou fugir",
        [ControllerButton.X] = "Ação secundária, como recarregar ou usar item",
        [ControllerButton.Y] = "Trocar arma/item ou abrir menu rápido",
        [ControllerButton.LeftShoulder] = "Segurar para mirar ou trocar de item pela esquerda",
        [ControllerButton.RightShoulder] = "Atirar, atacar ou trocar de item pela direita",
        [ControllerButton.LeftTrigger] = "Acelerar, mirar ou frear (gatilho esquerdo, analógico)",
        [ControllerButton.RightTrigger] = "Atirar ou acelerar (gatilho direito, analógico)",
        [ControllerButton.Back] = "Abrir mapa ou menu de seleção (também chamado de 'View')",
        [ControllerButton.Start] = "Abrir o menu de pausa (também chamado de 'Menu')",
        [ControllerButton.LeftThumb] = "Clicar no manche esquerdo: geralmente 'correr'",
        [ControllerButton.RightThumb] = "Clicar no manche direito: geralmente 'olhar ao redor'",
        [ControllerButton.DPadUp] = "Direcional para cima: trocar item rapidamente",
        [ControllerButton.DPadDown] = "Direcional para baixo: trocar item rapidamente",
        [ControllerButton.DPadLeft] = "Direcional para esquerda: trocar item rapidamente",
        [ControllerButton.DPadRight] = "Direcional para direita: trocar item rapidamente",
    };

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is ControllerButton button && Descriptions.TryGetValue(button, out var description)
            ? description
            : "";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
