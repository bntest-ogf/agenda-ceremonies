using System.Globalization;
using System.Text.RegularExpressions;

namespace Api.Ical;

public static partial class SemaineIso
{
    [GeneratedRegex(@"^(\d{4})-W(\d{2})$")]
    private static partial Regex Format();

    // Retourne les bornes [lundi 00:00, lundi suivant 00:00[ de la semaine, exprimées en UTC
    // d'après le fuseau de l'agence. Null si la semaine est invalide.
    public static (DateTime DebutUtc, DateTime FinUtc)? Bornes(string? semaine, TimeZoneInfo fuseau)
    {
        var m = semaine is null ? null : Format().Match(semaine);
        if (m is null || !m.Success)
        {
            return null;
        }

        var annee = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        var numero = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
        if (annee is < 1 or > 9998 || numero < 1 || numero > ISOWeek.GetWeeksInYear(annee))
        {
            return null;
        }

        var lundi = ISOWeek.ToDateTime(annee, numero, DayOfWeek.Monday);
        return (VersUtc(lundi, fuseau), VersUtc(lundi.AddDays(7), fuseau));
    }

    private static DateTime VersUtc(DateTime locale, TimeZoneInfo fuseau)
    {
        var nonSpecifie = DateTime.SpecifyKind(locale, DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(nonSpecifie, fuseau);
    }
}
