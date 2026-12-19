using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace GUI.Converters;

public class DurationFormatConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not double duration) return "--:--";
        TimeSpan ts = TimeSpan.FromSeconds(duration);
        if (ts.TotalHours >= 1)
            return ts.ToString(@"h\:mm\:ss\.ff");
        return ts.ToString(@"m\:ss\.ff");
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class SampleRateFormatConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not double rate) return "--";
        return $"{rate / 1000.0:F1}k";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class ChannelsFormatConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        // 对齐 Mockup：显示纯数字（1/2），布局如 5.1 / 7.1.4 待 Core 层扩展 ATL ChannelLayout 后支持
        return value switch
        {
            int ch => ch.ToString(),
            null => "--",
            _ => value.ToString() ?? "--",
        };
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class RatingStarsConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not uint rating || rating == 0) return "☆☆☆☆☆";
        return new string('★', (int)rating) + new string('☆', 5 - (int)rating);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class DurationToSliderMaxConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not double duration) return 1.0;
        return Math.Ceiling(duration);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class PositionFormatConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not double pos) return "0:00";
        TimeSpan ts = TimeSpan.FromSeconds(pos);
        return ts.ToString(@"m\:ss");
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class InverseBoolConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool b) return !b;
        return true;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is bool b) return !b;
        return true;
    }
}

public class HalfDoubleConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is double d && !double.IsNaN(d) && !double.IsInfinity(d))
            return d / 2.0;
        return 400.0;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class FileSizeConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not long bytes || bytes <= 0) return "--";
        string[] sizes = ["B", "KB", "MB", "GB", "TB"];
        int order = 0;
        double size = bytes;
        while (size >= 1024 && order < sizes.Length - 1)
        {
            order++;
            size /= 1024;
        }
        return order == 0 ? $"{size:F0} {sizes[order]}" : $"{size:F1} {sizes[order]}";
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class DurationShortConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not double duration) return "--:--";
        TimeSpan ts = TimeSpan.FromSeconds(duration);
        return ts.ToString(@"m\:ss");
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class RatingToStarsListConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        int rating = value is uint r ? (int)r : 0;
        bool[] stars = new bool[5];
        for (int i = 0; i < 5; i++)
            stars[i] = i < rating;
        return stars;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// 星级填充判断：输入 RatingValue（uint），parameter 为星索引（1-5），
/// 返回该星是否显示为填充；Inverse=true 时取反（空星用）。
/// </summary>
public class StarIndexFillConverter : IValueConverter
{
    public bool Inverse { get; set; }

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        uint rating = value is uint r ? r : 0;
        int index = parameter is string s && int.TryParse(s, out int i) ? i : 0;
        bool filled = index > 0 && rating >= (uint)index;
        return Inverse ? !filled : filled;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class StringToListConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string text || string.IsNullOrWhiteSpace(text)) return Array.Empty<string>();
        return text.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class MiddleTruncateConverter : IValueConverter
{
    const int KeepTail = 10;

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string text || string.IsNullOrEmpty(text)) return value;

        int maxLength = 60;
        if (parameter != null && int.TryParse(parameter.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int parsed))
            maxLength = parsed;

        if (text.Length <= maxLength) return text;

        int head = maxLength - KeepTail - 3;
        if (head <= 0) return text[..maxLength];

        return string.Concat(text.AsSpan(0, head), "...", text.AsSpan(text.Length - KeepTail, KeepTail));
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class ToUpperConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is string s ? s.ToUpperInvariant() : value;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// object → bool：非 null 返回 true。用于 Classes.active 绑定（筛选 chip 激活高亮）。
/// </summary>
public class HasValueConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is not null;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// 音量 0..1 → 轨道填充宽度（px）。轨道宽度常量需与 XAML 中的轨道 Width 保持一致。
/// </summary>
public class VolumeToWidthConverter : IValueConverter
{
    const double TrackWidth = 96;

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        return value is double v ? Math.Clamp(v, 0, 1) * TrackWidth : 0.0;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// 播放进度 0..1 → GridLength（star 比例），用于波形区已播区域列宽。
/// </summary>
public class ProgressToGridLengthConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is double fraction && !double.IsNaN(fraction))
            return new GridLength(Math.Clamp(fraction, 0, 1), GridUnitType.Star);
        return new GridLength(0, GridUnitType.Star);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// 从 tag 名称 hash 生成 chip 颜色。
/// Parameter: "Background" | "Foreground" | "Border"
/// 背景暗、文字亮、边框半透明——与设计稿一致。
/// Post-MVP 可替换为语义颜色映射。
/// </summary>
public class TagColorConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not string tag || string.IsNullOrEmpty(tag))
            return Brushes.Transparent;

        string mode = parameter as string ?? "Background";
        int hash = Math.Abs(tag.ToLowerInvariant().GetHashCode());
        double hue = (hash % 360) / 360.0;

        // HSL → RGB（S=0.6, L 按模式调整）
        double s = 0.6;
        double l = mode switch
        {
            "Background" => 0.15, // 暗
            "Foreground" => 0.70, // 亮
            "Border" => 0.50,    // 中
            _ => 0.15,
        };
        double a = mode == "Border" ? 0.25 : 1.0;

        (double r, double g, double b) = HslToRgb(hue, s, l);
        return new SolidColorBrush(new Color(
            (byte)(a * 255),
            (byte)(r * 255),
            (byte)(g * 255),
            (byte)(b * 255)));
    }

    static (double r, double g, double b) HslToRgb(double h, double s, double l)
    {
        double c = (1 - Math.Abs(2 * l - 1)) * s;
        double x = c * (1 - Math.Abs(h * 6 % 2 - 1));
        double m = l - c / 2;
        double r, g, b;
        if (h < 1.0 / 6) { r = c; g = x; b = 0; }
        else if (h < 2.0 / 6) { r = x; g = c; b = 0; }
        else if (h < 3.0 / 6) { r = 0; g = c; b = x; }
        else if (h < 4.0 / 6) { r = 0; g = x; b = c; }
        else if (h < 5.0 / 6) { r = x; g = 0; b = c; }
        else { r = c; g = 0; b = x; }
        return (r + m, g + m, b + m);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

/// <summary>
/// bool → 高亮画刷。true 返回 PrimaryContainerPaleBrush，false 返回 Transparent。
/// 用于标签列表激活态背景绑定。
/// </summary>
public class BoolToSelectionBrushConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool active = value is bool b && b;
        if (active)
        {
            if (Application.Current?.Resources.TryGetValue("SurfaceContainerHighestBrush", out object? res) == true
                && res is IBrush brush)
                return brush;
            return Brushes.Transparent;
        }
        return Brushes.Transparent;
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public static class ValueConverters
{
    public static readonly IValueConverter DurationFormat = new DurationFormatConverter();
    public static readonly IValueConverter SampleRateFormat = new SampleRateFormatConverter();
    public static readonly IValueConverter ChannelsFormat = new ChannelsFormatConverter();
    public static readonly IValueConverter RatingStars = new RatingStarsConverter();
    public static readonly IValueConverter DurationToSliderMax = new DurationToSliderMaxConverter();
    public static readonly IValueConverter PositionFormat = new PositionFormatConverter();
    public static readonly IValueConverter InverseBool = new InverseBoolConverter();
    public static readonly IValueConverter HalfDouble = new HalfDoubleConverter();
    public static readonly IValueConverter MiddleTruncate = new MiddleTruncateConverter();
    public static readonly IValueConverter FileSizeFormat = new FileSizeConverter();
    public static readonly IValueConverter DurationShort = new DurationShortConverter();
    public static readonly IValueConverter RatingToStarsList = new RatingToStarsListConverter();
    public static readonly IValueConverter StringToList = new StringToListConverter();
    public static readonly IValueConverter TagColor = new TagColorConverter();
    public static readonly IValueConverter ToUpper = new ToUpperConverter();
    public static readonly IValueConverter HasValue = new HasValueConverter();
    public static readonly IValueConverter VolumeToWidth = new VolumeToWidthConverter();
    public static readonly IValueConverter ProgressToGridLength = new ProgressToGridLengthConverter();
    public static readonly IValueConverter BoolToSelectionBrush = new BoolToSelectionBrushConverter();
}
