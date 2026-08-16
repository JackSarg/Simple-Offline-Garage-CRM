using System.Globalization;
using System.Text.RegularExpressions;
using System.Windows.Data;

namespace SimpleOfflineGarageCRM.UI.Converters;

/// <summary>
/// Converts PascalCase enum values to human-readable display strings.
/// E.g. HybridPetrol → "Hybrid Petrol", BankTransfer → "Bank Transfer"
/// </summary>
[ValueConversion(typeof(object), typeof(string))]
public class EnumDisplayConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is null)
            return parameter?.ToString() == "filter" ? "All" : "(Not specified)";
        return Regex.Replace(value.ToString()!, "([A-Z])", " $1").Trim();
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
