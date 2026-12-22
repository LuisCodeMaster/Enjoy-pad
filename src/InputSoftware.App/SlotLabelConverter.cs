using System.Globalization;
using System.Windows.Data;

namespace InputSoftware.App;

public sealed class SlotLabelConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is int slot ? $"Controle {slot + 1}" : "";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
