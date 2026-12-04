using System.Text.RegularExpressions;
using Application.Ceremonies;
using Domain;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure;

public sealed class DepotCeremoniesEf(AgendaDbContext db) : IDepotCeremonies
{
    public Task<IReadOnlyList<CeremonieEnregistree>> ListerPourSalleAsync(
        Guid salleId, DateTime debutUtc, DateTime finUtc, CancellationToken cancellationToken = default) =>
        ListerAsync(c => c.SalleId == salleId, debutUtc, finUtc, cancellationToken);

    public Task<IReadOnlyList<CeremonieEnregistree>> ListerPourEquipeAsync(
        Guid equipeId, DateTime debutUtc, DateTime finUtc, CancellationToken cancellationToken = default) =>
        ListerAsync(c => c.EquipeId == equipeId, debutUtc, finUtc, cancellationToken);

    public async Task<Result> EnregistrerSiDisponibleAsync(
        Ceremonie ceremonie, CancellationToken cancellationToken = default)
    {
        var resultat = await EnregistrerSiDisponibleAvecIdAsync(ceremonie, cancellationToken);
        return resultat.EstSucces ? Result.Succes() : Result.Echec(resultat.Erreur!);
    }

    public async Task<Result<Guid>> EnregistrerSiDisponibleAvecIdAsync(
        Ceremonie ceremonie, CancellationToken cancellationToken = default)
    {
        if (!Regex.IsMatch(ceremonie.ReferenceDossier, @"\ADOS-\d{4}-\d{4}\z", RegexOptions.CultureInvariant))
            return Result<Guid>.Echec(ErreurMetier.Validation("La référence de dossier est invalide."));

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        // A write lock serializes availability checks on SQLite before either caller reads.
        var locksAcquis = await db.Database.ExecuteSqlRawAsync(
            "UPDATE AgendaMutexes SET Revision = Revision + 1 WHERE Id = 1",
            cancellationToken);
        if (locksAcquis != 1)
            throw new InvalidOperationException("Le verrou d'agenda est absent.");

        var agenceValide = await db.Salles.AnyAsync(
            s => s.Id == ceremonie.SalleId && s.AgenceId == ceremonie.AgenceId, cancellationToken)
            && await db.Equipes.AnyAsync(
                e => e.Id == ceremonie.EquipeId && e.AgenceId == ceremonie.AgenceId, cancellationToken);
        if (!agenceValide)
        {
            await transaction.RollbackAsync(cancellationToken);
            return Result<Guid>.Echec(ErreurMetier.Validation("La salle et l'équipe doivent appartenir à l'agence."));
        }

        if (!await db.TypesCeremonie.AnyAsync(t => t.Code == ceremonie.Type, cancellationToken))
        {
            await transaction.RollbackAsync(cancellationToken);
            return Result<Guid>.Echec(ErreurMetier.Validation("Le type de cérémonie est inconnu."));
        }

        var collisionsSalle = await ListerAsync(
            c => c.SalleId == ceremonie.SalleId,
            ceremonie.DebutUtc,
            ceremonie.FinUtc,
            cancellationToken);
        if (Chevauche(collisionsSalle, ceremonie))
        {
            await transaction.RollbackAsync(cancellationToken);
            return Result<Guid>.Echec(new ErreurMetier("conflit_salle", "La salle est déjà occupée sur ce créneau."));
        }

        var collisionsEquipe = await ListerAsync(
            c => c.EquipeId == ceremonie.EquipeId,
            ceremonie.DebutUtc,
            ceremonie.FinUtc,
            cancellationToken);
        if (Chevauche(collisionsEquipe, ceremonie))
        {
            await transaction.RollbackAsync(cancellationToken);
            return Result<Guid>.Echec(new ErreurMetier("conflit_equipe", "L'équipe est déjà occupée sur ce créneau."));
        }

        var identifiant = Guid.NewGuid();
        db.Ceremonies.Add(new CeremonieStockee
        {
            Id = identifiant,
            ReferenceDossier = ceremonie.ReferenceDossier,
            Type = ceremonie.Type,
            AgenceId = ceremonie.AgenceId,
            SalleId = ceremonie.SalleId,
            EquipeId = ceremonie.EquipeId,
            DebutUtc = ceremonie.DebutUtc,
            DureeMinutes = ceremonie.DureeMinutes,
            Statut = (StatutCeremonie)(int)ceremonie.Statut,
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<Guid>.Succes(identifiant);
    }

    public Task<string?> TrouverFuseauAgenceAsync(Guid agenceId, CancellationToken cancellationToken = default) =>
        db.Agences.AsNoTracking()
            .Where(a => a.Id == agenceId)
            .Select(a => a.FuseauIana)
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<CeremonieEnregistree?> TrouverCeremonieAsync(
        Guid ceremonieId, CancellationToken cancellationToken = default)
    {
        var ceremonie = await db.Ceremonies.AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == ceremonieId, cancellationToken);
        return ceremonie is null ? null : Convertir(ceremonie);
    }

    public async Task<bool> MettreAJourStatutAsync(
        Guid ceremonieId, StatutCeremonie statut, CancellationToken cancellationToken = default) =>
        await db.Ceremonies.Where(c => c.Id == ceremonieId)
            .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.Statut, (Domain.StatutCeremonie)(int)statut),
                cancellationToken) == 1;

    public Task<int> SupprimerExpireesAsync(DateTime maintenantUtc, CancellationToken cancellationToken = default) =>
        db.Ceremonies
            .Where(c => c.DebutUtc.AddMinutes(c.DureeMinutes + Ceremonie.DureeConservationApresFinMinutes) <= maintenantUtc)
            .ExecuteDeleteAsync(cancellationToken);

    private async Task<IReadOnlyList<CeremonieEnregistree>> ListerAsync(
        System.Linq.Expressions.Expression<Func<CeremonieStockee, bool>> filtre,
        DateTime debutUtc, DateTime finUtc, CancellationToken cancellationToken)
    {
        var plancher = debutUtc.AddMinutes(-Ceremonie.DureeMaxMinutes);
        var candidats = await db.Ceremonies
            .AsNoTracking()
            .Where(filtre)
            .Where(c => c.Statut != StatutCeremonie.Annulee && c.DebutUtc < finUtc && c.DebutUtc > plancher)
            .OrderBy(c => c.DebutUtc)
            .ToListAsync(cancellationToken);

        return candidats
            .Where(c => c.DebutUtc.AddMinutes(c.DureeMinutes) > debutUtc)
            .Select(Convertir)
            .ToArray();
    }

    private static bool Chevauche(IReadOnlyList<CeremonieEnregistree> candidates, Ceremonie candidate) =>
        candidates.Any(c => c.DebutUtc < candidate.FinUtc && candidate.DebutUtc < c.DebutUtc.AddMinutes(c.DureeMinutes));

    private static CeremonieEnregistree Convertir(CeremonieStockee c) =>
        new(c.Id, c.ReferenceDossier, c.Type, c.AgenceId, c.SalleId, c.EquipeId,
            c.DebutUtc, c.DureeMinutes, (Domain.StatutCeremonie)(int)c.Statut);
}
