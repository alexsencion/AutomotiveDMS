using System.Globalization;

namespace AutomotiveDMS.Web.Extensions
{
    public static class DisplayFormat
    {
        public static string Money(decimal? value) =>
            value is { } v ? $"RD$ {v.ToString("N2", CultureInfo.InvariantCulture)}" : "-";

        public static string Kilometers(int? value) =>
            value is { } v ? $"{v.ToString("N0", CultureInfo.InvariantCulture)} km" : "-";
    }
}
