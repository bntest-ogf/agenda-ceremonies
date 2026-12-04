namespace Domain;

public sealed record ErreurMetier(string Code, string Message)
{
    public const string CodeValidation = "validation";
    public const string CodeTransitionInterdite = "transition_interdite";

    public static ErreurMetier Validation(string message) => new(CodeValidation, message);
}

public class Result
{
    protected Result(ErreurMetier? erreur) => Erreur = erreur;

    public ErreurMetier? Erreur { get; }

    public bool EstSucces => Erreur is null;

    public static Result Succes() => new(null);

    public static Result Echec(ErreurMetier erreur) => new(erreur);
}

public sealed class Result<T> : Result
{
    private readonly T? _valeur;

    private Result(T? valeur, ErreurMetier? erreur) : base(erreur) => _valeur = valeur;

    public T Valeur => EstSucces
        ? _valeur!
        : throw new InvalidOperationException("Pas de valeur sur un résultat en échec.");

    public static Result<T> Succes(T valeur) => new(valeur, null);

    public new static Result<T> Echec(ErreurMetier erreur) => new(default, erreur);
}
