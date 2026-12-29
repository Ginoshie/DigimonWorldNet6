using System;
using System.Globalization;
using System.Linq;
using System.Windows.Data;

namespace DigimonWorld.Frontend.WPF.Conversion;

/// <summary>Tells whether the font of the app, which comes from the game, has every character of a text. It leaves the others empty.</summary>
public sealed class GameFontCanShowConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is not string text || text.All(character => char.IsAscii(character) && character is not ('[' or ']' or '\\' or '^'));

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}