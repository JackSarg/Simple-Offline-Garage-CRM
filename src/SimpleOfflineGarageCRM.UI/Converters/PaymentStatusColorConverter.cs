using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using SimpleOfflineGarageCRM.Domain.Enums;

namespace SimpleOfflineGarageCRM.UI.Converters;

/// <summary>Converts a PaymentStatus enum value to a coloured SolidColorBrush for the status chip.</summary>
[ValueConversion(typeof(PaymentStatus), typeof(Brush))]
public class PaymentStatusColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value switch
        {
            PaymentStatus.Paid           => new SolidColorBrush(Color.FromRgb(0x1E, 0x8B, 0x4C)),
            PaymentStatus.Unpaid         => new SolidColorBrush(Color.FromRgb(0xC0, 0x39, 0x2B)),
            PaymentStatus.PartiallyPaid  => new SolidColorBrush(Color.FromRgb(0xD3, 0x8A, 0x00)),
            PaymentStatus.Void           => new SolidColorBrush(Color.FromRgb(0x7F, 0x8C, 0x8D)),
            _                            => Brushes.Gray
        };

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
