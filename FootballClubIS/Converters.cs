using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace FootballClubIS
{
    /// <summary>Converts a hex color string "#RRGGBB" to a SolidColorBrush.</summary>
    public class HexToBrushConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string hex)
            {
                try { return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); }
                catch { }
            }
            return Brushes.Transparent;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }

    /// <summary>
    /// Converts a double (percentage 0-100) to a DoubleCollection for StrokeDashArray.
    /// Creates a circular progress indicator around a circle with radius from parameter (default 34).
    /// </summary>
    public class PercentToStrokeDashConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            double percent = 0;
            if (value is double d) percent = d;
            else if (value is int i) percent = i;
            else if (value is float f) percent = f;

            double radius = 34;
            if (parameter is string s && double.TryParse(s, System.Globalization.NumberStyles.Any,
                System.Globalization.CultureInfo.InvariantCulture, out var pr))
                radius = pr;

            double circ = 2 * Math.PI * radius;
            double dash = circ * Math.Clamp(percent, 0, 100) / 100.0;
            double gap  = circ - dash;
            return new DoubleCollection { dash, gap };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }

    /// <summary>BooleanToVisibility: true→Visible, false→Collapsed.</summary>
    public class BoolToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is bool b && b ? Visibility.Visible : Visibility.Collapsed;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => value is Visibility v && v == Visibility.Visible;
    }

    /// <summary>InverseBoolToVisibility: false→Visible, true→Collapsed.</summary>
    public class InverseBoolToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
            => value is bool b && !b ? Visibility.Visible : Visibility.Collapsed;

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }


    /// <summary>
    /// Конвертирует непустую строку в Visibility.Visible, пустую — в Collapsed.
    /// Используется для показа текста ошибки.
    /// </summary>
    public class StringToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return string.IsNullOrWhiteSpace(value as string)
                ? Visibility.Collapsed
                : Visibility.Visible;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }

    /// <summary>
    /// Инвертирует bool-значение. true → false, false → true.
    /// Используется для блокировки кнопки во время загрузки.
    /// </summary>
    public class InverseBoolConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool b)
                return !b;
            return value;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool b)
                return !b;
            return value;
        }
    }

    /// <summary>Converts nationality string to a country flag emoji.</summary>
    public class NationalityToFlagConverter : IValueConverter
    {
        private static readonly System.Collections.Generic.Dictionary<string, string> _codes
            = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Россия"]       = "RU", ["Russia"]      = "RU",
            ["Бразилия"]     = "BR", ["Brazil"]      = "BR",
            ["Аргентина"]    = "AR", ["Argentina"]   = "AR",
            ["Германия"]     = "DE", ["Germany"]     = "DE",
            ["Франция"]      = "FR", ["France"]      = "FR",
            ["Испания"]      = "ES", ["Spain"]       = "ES",
            ["Португалия"]   = "PT", ["Portugal"]    = "PT",
            ["Украина"]      = "UA", ["Ukraine"]     = "UA",
            ["Беларусь"]     = "BY", ["Belarus"]     = "BY",
            ["Казахстан"]    = "KZ", ["Kazakhstan"]  = "KZ",
            ["Нигерия"]      = "NG", ["Nigeria"]     = "NG",
            ["Камерун"]      = "CM", ["Cameroon"]    = "CM",
            ["Хорватия"]     = "HR", ["Croatia"]     = "HR",
            ["Сербия"]       = "RS", ["Serbia"]      = "RS",
            ["Польша"]       = "PL", ["Poland"]      = "PL",
            ["Италия"]       = "IT", ["Italy"]       = "IT",
            ["Нидерланды"]   = "NL", ["Netherlands"] = "NL",
            ["Бельгия"]      = "BE", ["Belgium"]     = "BE",
            ["Англия"]       = "GB", ["England"]     = "GB",
            ["Грузия"]       = "GE", ["Georgia"]     = "GE",
            ["Армения"]      = "AM", ["Armenia"]     = "AM",
            ["Узбекистан"]   = "UZ", ["Uzbekistan"]  = "UZ",
        };

        private static string FlagFromCode(string twoLetter)
            => char.ConvertFromUtf32(0x1F1E6 + (char.ToUpper(twoLetter[0]) - 'A'))
             + char.ConvertFromUtf32(0x1F1E6 + (char.ToUpper(twoLetter[1]) - 'A'));

        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is not string nat || string.IsNullOrWhiteSpace(nat)) return "";
            if (_codes.TryGetValue(nat.Trim(), out var code)) return FlagFromCode(code);
            if (nat.Length == 2) return FlagFromCode(nat);
            return nat.Length > 3 ? nat[..3] : nat;
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => throw new NotSupportedException();
    }

    /// <summary>
    /// Конвертирует bool (IsDarkTheme) в текст: true → "Тёмная тема", false → "Светлая тема".
    /// </summary>
    public class ThemeTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isDark)
                return isDark ? "Тёмная тема" : "Светлая тема";
            return "Светлая тема";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
