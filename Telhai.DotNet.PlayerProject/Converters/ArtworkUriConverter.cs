using System;
using System.Globalization;
using System.IO;
using System.Windows.Data;
using System.Windows.Media.Imaging;

namespace Telhai.DotNet.PlayerProject.Converters;

public class ArtworkUriConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var input = value as string;
        var uri = string.IsNullOrWhiteSpace(input)
            ? new Uri("pack://application:,,,/Assets/default_cover.png", UriKind.Absolute)
            : MakeUri(input);

        var img = new BitmapImage();
        img.BeginInit();
        img.UriSource = uri;
        img.CacheOption = BitmapCacheOption.OnLoad;
        img.EndInit();
        img.Freeze();
        return img;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;

    private static Uri MakeUri(string input)
    {
        if (Uri.TryCreate(input, UriKind.Absolute, out var abs))
            return abs;

        // assume local path
        var full = Path.GetFullPath(input);
        return new Uri(full, UriKind.Absolute);
    }
}
