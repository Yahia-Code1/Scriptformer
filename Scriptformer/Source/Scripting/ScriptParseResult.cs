using System.Collections.Generic;

namespace Scriptformer.Scripting;

/// <summary>
/// Le résultat de la lecture d'un script : soit des commandes prêtes à exécuter,
/// soit la liste des erreurs à montrer au joueur (jamais les deux).
/// </summary>
public sealed class ScriptParseResult
{
    /// <summary>Les commandes du script, dans l'ordre (vide si le script est refusé).</summary>
    public IReadOnlyList<ScriptCommand> Commands { get; }
    /// <summary>Les erreurs trouvées (vide si le script est correct).</summary>
    public IReadOnlyList<ScriptError> Errors { get; }
    /// <summary>Vrai si le script ne contient aucune erreur.</summary>
    public bool IsValid => Errors.Count == 0;

    private ScriptParseResult(IReadOnlyList<ScriptCommand> commands, IReadOnlyList<ScriptError> errors)
    {
        Commands = commands;
        Errors = errors;
    }

    /// <summary>Crée un résultat réussi avec la liste des commandes.</summary>
    public static ScriptParseResult Success(List<ScriptCommand> commands) => new(commands, new List<ScriptError>());
    /// <summary>Crée un résultat en échec avec la liste des erreurs.</summary>
    public static ScriptParseResult Failure(List<ScriptError> errors) => new(new List<ScriptCommand>(), errors);
}