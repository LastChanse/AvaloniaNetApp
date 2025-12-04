using Avalonia.Data.Converters;
using Avalonia.Media;
using System;
using System.Globalization;

public class BoolToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is bool b && b ? Brushes.Orange : Brushes.LightBlue;
    }
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotImplementedException();
}
