using System.Globalization;

namespace Fundwise.Helpers;

public static class MoneyExtensions
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    /// <summary>100000 -> "Rs 100,000" ; -2000.5 -> "-Rs 2,000.50"</summary>
    public static string ToRs(this decimal value)
    {
        var abs = Math.Abs(value);
        var text = abs == decimal.Truncate(abs) ? abs.ToString("N0", Inv) : abs.ToString("N2", Inv);
        return (value < 0 ? "-Rs " : "Rs ") + text;
    }

    /// <summary>DD/MM/YYYY</summary>
    public static string ToDmy(this DateTime value) => value.ToString("dd/MM/yyyy", Inv);

    /// <summary>DD/MM/YYYY HH:mm</summary>
    public static string ToDmyHm(this DateTime value) => value.ToString("dd/MM/yyyy HH:mm", Inv);
}
