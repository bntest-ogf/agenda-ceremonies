using System.Globalization;
using System.Text;

namespace Api.Ical;

public static class IcalWriter
{
    private const string FinDeLigne = "\r\n";

    public static string Ecrire(IEnumerable<CeremonieExportable> ceremonies, DateTimeOffset genereLe)
    {
        var sb = new StringBuilder();
        Ligne(sb, "BEGIN:VCALENDAR");
        Ligne(sb, "VERSION:2.0");
        Ligne(sb, "PRODID:-//Agenda des ceremonies//FR");
        Ligne(sb, "CALSCALE:GREGORIAN");

        foreach (var c in ceremonies)
        {
            Ligne(sb, "BEGIN:VEVENT");
            Ligne(sb, $"UID:{c.Id}@agenda-ceremonies");
            Ligne(sb, $"DTSTAMP:{Format(genereLe.UtcDateTime)}");
            Ligne(sb, $"DTSTART:{Format(c.DebutUtc)}");
            Ligne(sb, $"DTEND:{Format(c.DebutUtc.AddMinutes(c.DureeMinutes))}");
            Ligne(sb, $"SUMMARY:{Echapper($"{c.Type} {c.ReferenceDossier}")}");
            Ligne(sb, $"STATUS:{(c.Statut == StatutCeremonie.Confirmee ? "CONFIRMED" : "TENTATIVE")}");
            Ligne(sb, "END:VEVENT");
        }

        Ligne(sb, "END:VCALENDAR");
        return sb.ToString();
    }

    private static string Format(DateTime utc) =>
        utc.ToString("yyyyMMdd'T'HHmmss'Z'", CultureInfo.InvariantCulture);

    private static string Echapper(string texte) =>
        texte.Replace("\\", "\\\\").Replace(";", "\\;").Replace(",", "\\,").Replace("\n", "\\n");

    // RFC 5545 §3.1 : lignes repliées à 75 octets maximum, sans couper un caractère UTF-8.
    private static void Ligne(StringBuilder sb, string ligne)
    {
        var courant = new StringBuilder();
        var octets = 0;
        foreach (var rune in ligne.EnumerateRunes())
        {
            var taille = rune.Utf8SequenceLength;
            if (octets + taille > 75)
            {
                sb.Append(courant).Append(FinDeLigne);
                courant.Clear().Append(' ');
                octets = 1;
            }

            courant.Append(rune.ToString());
            octets += taille;
        }

        sb.Append(courant).Append(FinDeLigne);
    }
}
