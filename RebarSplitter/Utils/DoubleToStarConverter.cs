using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace RebarSplitter.Utils;

public class DoubleToStarConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is double val)
        {
            // Lấy 1000mm làm mốc chuẩn = 1 phần (1*)
            double ratio = val / 1000.0;

            // Giới hạn tỉ lệ hiển thị để hình không bị méo mó nếu nhập số quá nhỏ hoặc quá to
            if (ratio < 0.2) ratio = 0.2;
            if (ratio > 4.0) ratio = 4.0;

            return new GridLength(ratio, GridUnitType.Star);
        }
        return new GridLength(1, GridUnitType.Star);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return System.Windows.Data.Binding.DoNothing;
    }
}