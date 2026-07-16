using System;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Data;

namespace ShippoTracker.Converters
{
    /// <summary>
    /// Converts a boolean value to a Visibility value.
    /// true  => Visible
    /// false => Collapsed
    /// </summary>
    public class BoolToVisibilityConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            if (value is bool boolValue)
            {
                return boolValue ? Visibility.Visible : Visibility.Collapsed;
            }
            return Visibility.Collapsed;
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            if (value is Visibility visibility)
            {
                return visibility == Visibility.Visible;
            }
            return false;
        }
    }
}
