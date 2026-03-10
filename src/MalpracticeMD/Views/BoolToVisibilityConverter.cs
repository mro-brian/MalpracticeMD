using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace MalpracticeMD.Views;

public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is true ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is Visibility.Visible;
    }
}

public class ViewModeToCheckedConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is ViewModels.ViewMode mode && parameter is string modeStr)
        {
            return mode.ToString() == modeStr;
        }
        return false;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is true && parameter is string modeStr)
        {
            return Enum.Parse<ViewModels.ViewMode>(modeStr);
        }
        return Binding.DoNothing;
    }
}
