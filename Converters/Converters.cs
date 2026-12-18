using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace KanbanBoard.Converters;

/// <summary>Строка с цветом (#RRGGBB или имя) → SolidColorBrush.</summary>
public sealed class StringToBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string s && ColorConverter.ConvertFromString(s) is Color c)
            return new SolidColorBrush(c);
        return Brushes.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}

/// <summary>true → Visible, false → Collapsed (с поддержкой инверсии через параметр "Invert").</summary>
public sealed class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var flag = value is true;
        if (parameter is string p && p.Equals("Invert", StringComparison.OrdinalIgnoreCase))
            flag = !flag;
        return flag ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}

/// <summary>Процент (0–100) → доля GridLength в звёздных единицах; Invert даёт остаток до 100.</summary>
public sealed class PercentToStarConverter : IValueConverter
{
    public bool Invert { get; set; }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var percent = value is int n ? Math.Clamp(n, 0, 100) : 0;
        if (Invert) percent = 100 - percent;
        // Минимальная ненулевая доля, чтобы колонки с шириной 0 не схлопывались.
        return new GridLength(Math.Max(percent, 0.001), GridUnitType.Star);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}

/// <summary>Количество → Visibility (0 → Collapsed).</summary>
public sealed class CountToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is int n && n > 0 ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}
