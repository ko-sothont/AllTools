using System;
using System.Globalization;
using System.Windows.Data;

namespace RebarSplitter.Utils;

public class ModeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value == null || parameter == null) return false;
        return value.ToString() == parameter.ToString();
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value != null && (bool)value)
        {
            return int.Parse(parameter.ToString());
        }
        // Gọi đích danh Binding của WPF để tránh xung đột với Revit
        return System.Windows.Data.Binding.DoNothing;
    }
}