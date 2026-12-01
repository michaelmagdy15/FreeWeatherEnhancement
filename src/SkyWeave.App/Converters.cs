using System;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace SkyWeave.App;

public class BoolToBrushConverter : IValueConverter
{
    public static readonly BoolToBrushConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool b && b)
            return new SolidColorBrush(Colors.LimeGreen);
        return new SolidColorBrush(Colors.Red);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public class ThresholdToBrushConverter : IValueConverter
{
    public static readonly ThresholdToBrushConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is double d)
        {
            var threshold = parameter is string s && double.TryParse(s, out var t) ? t : 0.5;
            if (d >= threshold)
                return new SolidColorBrush(Color.FromRgb(255, 71, 87));
            return new SolidColorBrush(Color.FromRgb(0, 210, 211));
        }
        return new SolidColorBrush(Colors.Gray);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public class FlightCategoryToBrushConverter : IValueConverter
{
    public static readonly FlightCategoryToBrushConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string category)
        {
            var color = FlightCategoryColor(category);
            return new SolidColorBrush(color);
        }
        return new SolidColorBrush(Colors.Gray);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }

    public static Color FlightCategoryColor(string category)
    {
        return category.ToUpperInvariant() switch
        {
            "VFR" => Color.FromRgb(0x2E, 0xCC, 0x71),
            "MVFR" => Color.FromRgb(0xF3, 0x9C, 0x12),
            "IFR" => Color.FromRgb(0xE6, 0x7E, 0x22),
            "LIFR" => Color.FromRgb(0xFF, 0x4D, 0x4D),
            _ => Color.FromRgb(0x9A, 0xA3, 0xB2)
        };
    }
}

public class FlightCategoryToChipBrushConverter : IValueConverter
{
    public static readonly FlightCategoryToChipBrushConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var color = value is string category
            ? FlightCategoryToBrushConverter.FlightCategoryColor(category)
            : Color.FromRgb(0x9A, 0xA3, 0xB2);
        return new SolidColorBrush(Color.FromArgb(51, color.R, color.G, color.B));
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public class IndexToProgressConverter : IValueConverter
{
    public static readonly IndexToProgressConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string s && s.EndsWith("%"))
        {
            if (double.TryParse(s[..^1], out var d))
                return Math.Clamp(d / 100.0, 0.0, 1.0);
        }
        return 0.0;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public class IndexToProgressValueConverter : IValueConverter
{
    public static readonly IndexToProgressValueConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is string s && s.EndsWith("%"))
        {
            if (double.TryParse(s[..^1], out var d))
                return Math.Clamp(d, 0.0, 100.0);
        }
        return 0.0;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public class BoolToOpacityConverter : IValueConverter
{
    public static readonly BoolToOpacityConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool b)
            return b ? 1.0 : 0.3;
        return 0.3;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public class BooleanToVisibilityConverter : IValueConverter
{
    public static readonly BooleanToVisibilityConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var invert = parameter is string p && p.Equals("Inverse", StringComparison.OrdinalIgnoreCase);
        if (value is bool b)
        {
            var visible = invert ? !b : b;
            return visible ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
        }
        return invert ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public class StringNotEmptyToVisibilityConverter : IValueConverter
{
    public static readonly StringNotEmptyToVisibilityConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var invert = parameter is string p && p.Equals("Inverse", StringComparison.OrdinalIgnoreCase);
        var notEmpty = value is string s && !string.IsNullOrWhiteSpace(s);
        var visible = invert ? !notEmpty : notEmpty;
        return visible ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public class InverseBoolConverter : IValueConverter
{
    public static readonly InverseBoolConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is bool b ? !b : true;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is bool b ? !b : false;
    }
}

public class InverseBoolToVisibilityConverter : IValueConverter
{
    public static readonly InverseBoolToVisibilityConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var visible = value is bool b ? !b : true;
        return visible ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public class EnumEqualsConverter : IValueConverter
{
    public static readonly EnumEqualsConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value == null || parameter == null) return false;
        return string.Equals(value.ToString(), parameter.ToString(), StringComparison.OrdinalIgnoreCase);
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is true && parameter != null && targetType.IsEnum)
        {
            return Enum.Parse(targetType, parameter.ToString()!, ignoreCase: true);
        }
        return System.Windows.Data.Binding.DoNothing;
    }
}

public class EnumToVisibilityConverter : IValueConverter
{
    public static readonly EnumToVisibilityConverter Instance = new();

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value == null || parameter == null) return System.Windows.Visibility.Collapsed;
        return string.Equals(value.ToString(), parameter.ToString(), StringComparison.OrdinalIgnoreCase)
            ? System.Windows.Visibility.Visible
            : System.Windows.Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public class HealthStatusToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush OkBrush = CreateFrozen("#22C55E");
    private static readonly SolidColorBrush DegradedBrush = CreateFrozen("#F59E0B");
    private static readonly SolidColorBrush OfflineBrush = CreateFrozen("#EF4444");
    private static readonly SolidColorBrush UnknownBrush = CreateFrozen("#64748B");

    private static SolidColorBrush CreateFrozen(string hex)
    {
        var b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        b.Freeze();
        return b;
    }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value switch
        {
            SkyWeave.Core.Models.SourceHealthState.Ok => OkBrush,
            SkyWeave.Core.Models.SourceHealthState.Degraded => DegradedBrush,
            SkyWeave.Core.Models.SourceHealthState.Offline => OfflineBrush,
            _ => UnknownBrush
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public class IndexToSegmentFillConverter : IValueConverter
{
    private static readonly SolidColorBrush OffBrush = CreateFrozen("#1C2740");
    private static readonly SolidColorBrush LowBrush = CreateFrozen("#22C55E");
    private static readonly SolidColorBrush MidBrush = CreateFrozen("#F59E0B");
    private static readonly SolidColorBrush HighBrush = CreateFrozen("#EF4444");
    private static readonly SolidColorBrush ExtremeBrush = CreateFrozen("#D946EF");

    private static SolidColorBrush CreateFrozen(string hex)
    {
        var b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        b.Freeze();
        return b;
    }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        double val = value switch
        {
            double d => d,
            float f => f,
            int i => i / 100.0,
            _ => 0.0
        };
        double threshold = 0.1;
        if (parameter != null && double.TryParse(parameter.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var parsed))
            threshold = parsed;

        if (val < threshold - 0.05) return OffBrush;
        if (threshold >= 0.85) return ExtremeBrush;
        if (threshold >= 0.65) return HighBrush;
        if (threshold >= 0.35) return MidBrush;
        return LowBrush;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public class NullOrEmptyToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var invert = parameter is string s && s.Equals("Invert", StringComparison.OrdinalIgnoreCase);
        bool hasContent = value switch
        {
            null => false,
            string str => !string.IsNullOrWhiteSpace(str),
            System.Collections.ICollection col => col.Count > 0,
            _ => true
        };
        bool visible = invert ? !hasContent : hasContent;
        return visible ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

public class SeverityTextToBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush OkBrush = CreateFrozen("#22C55E");
    private static readonly SolidColorBrush WarnBrush = CreateFrozen("#F59E0B");
    private static readonly SolidColorBrush ErrBrush = CreateFrozen("#EF4444");
    private static readonly SolidColorBrush InfoBrush = CreateFrozen("#38BDF8");

    private static SolidColorBrush CreateFrozen(string hex)
    {
        var b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        b.Freeze();
        return b;
    }

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return (value?.ToString()?.ToUpperInvariant()) switch
        {
            "OK" => OkBrush,
            "WARN" => WarnBrush,
            "ERR" => ErrBrush,
            _ => InfoBrush
        };
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
