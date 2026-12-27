using System;
using System.Globalization;
using System.Windows.Data;
using DigimonWorld.Frontend.Common.Services;
using MemoryAccess.MemoryValues.World;

namespace DigimonWorld.Frontend.WPF.Conversion;

public sealed class ItemToIconPathConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(value);

        Item item = (Item)value;

        return "/" + ImagePath.ItemIcon(item.Id, item.Name);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}