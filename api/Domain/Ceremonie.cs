namespace Domain;

public enum StatutCeremonie
{
    AConfirmer,
    Confirmee,
    Annulee,
}

public sealed class Ceremonie
{
    public const int DureeMinMinutes = 15;
    public const int DureeMaxMinutes = 240;
    public const int PasDureeMinutes = 5;

    private Ceremonie(
        string referenceDossier, string type, Guid agenceId, Guid salleId, Guid equipeId,
        DateTime debutUtc, int dureeMinutes)
    {
        ReferenceDossier = referenceDossier;
        Type = type;
        AgenceId = agenceId;
        SalleId = salleId;
        EquipeId = equipeId;
        DebutUtc = debutUtc;
        DureeMinutes = dureeMinutes;
        Statut = StatutCeremonie.AConfirmer;
    }

    public string ReferenceDossier { get; }
    public string Type { get; }
    public Guid AgenceId { get; }
    public Guid SalleId { get; }
    public Guid EquipeId { get; }
    public DateTime DebutUtc { get; }
    public int DureeMinutes { get; }
    public StatutCeremonie Statut { get; private set; }

    public DateTime FinUtc => DebutUtc.AddMinutes(DureeMinutes);

    // R1, R4, R5, R6
    public static Result<Ceremonie> Planifier(
        string referenceDossier, string type, Guid agenceId, Guid salleId, Guid equipeId,
        DateTime debutUtc, int dureeMinutes, TimeZoneInfo fuseauAgence, TimeProvider horloge)
    {
        if (debutUtc.Kind != DateTimeKind.Utc)
            return Echec("Le début doit être exprimé en UTC.");

        if (dureeMinutes < DureeMinMinutes || dureeMinutes > DureeMaxMinutes || dureeMinutes % PasDureeMinutes != 0)
            return Echec($"La durée doit être comprise entre {DureeMinMinutes} et {DureeMaxMinutes} minutes, par pas de {PasDureeMinutes}.");

        if (debutUtc < horloge.GetUtcNow().UtcDateTime)
            return Echec("Le début ne peut pas être dans le passé.");

        var debutLocal = TimeZoneInfo.ConvertTimeFromUtc(debutUtc, fuseauAgence);
        var finLocal = TimeZoneInfo.ConvertTimeFromUtc(debutUtc.AddMinutes(dureeMinutes), fuseauAgence);
        var finDansLeJour = finLocal.Date == debutLocal.Date
            || (finLocal.TimeOfDay == TimeSpan.Zero && finLocal.Date == debutLocal.Date.AddDays(1));
        if (!finDansLeJour)
            return Echec("La cérémonie ne peut pas traverser minuit dans le fuseau de l'agence.");

        return Result<Ceremonie>.Succes(
            new Ceremonie(referenceDossier, type, agenceId, salleId, equipeId, debutUtc, dureeMinutes));
    }

    // R7 : intervalles [début, fin[ ; R11 : une cérémonie annulée est ignorée.
    public bool ChevaucheAvec(Ceremonie autre) =>
        Statut != StatutCeremonie.Annulee
        && autre.Statut != StatutCeremonie.Annulee
        && DebutUtc < autre.FinUtc
        && autre.DebutUtc < FinUtc;

    // R10
    public Result ChangerStatut(StatutCeremonie cible)
    {
        var autorisee = (Statut, cible) is
            (StatutCeremonie.AConfirmer, StatutCeremonie.Confirmee)
            or (StatutCeremonie.AConfirmer, StatutCeremonie.Annulee)
            or (StatutCeremonie.Confirmee, StatutCeremonie.Annulee);

        if (!autorisee)
            return Result.Echec(new ErreurMetier(
                ErreurMetier.CodeTransitionInterdite,
                $"Transition interdite : {Statut} vers {cible}."));

        Statut = cible;
        return Result.Succes();
    }

    private static Result<Ceremonie> Echec(string message) =>
        Result<Ceremonie>.Echec(ErreurMetier.Validation(message));
}
