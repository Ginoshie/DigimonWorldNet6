using System;
using System.Globalization;
using System.Windows.Data;
using DigimonWorld.Frontend.Common.Services;

namespace DigimonWorld.Frontend.WPF.Conversion;

public sealed class DigimonNameToIconPathConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(value);

        string? name = value.ToString();

        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        return "/" + ImagePath.DigimonIcon(name);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
