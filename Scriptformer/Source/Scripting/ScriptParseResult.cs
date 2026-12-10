using System.Collections.Generic;

namespace Scriptformer.Scripting;

/// <summary>
/// Le résultat de la lecture d'un script : soit des commandes prêtes à exécuter,
/// soit la liste des erreurs à montrer au joueur (jamais les deux).
/// </summary>
public sealed class ScriptParseResult
{
    public IReadOnlyList<ScriptCommand> Commands { get; }
    public IReadOnlyList<ScriptError> Errors { get; }
    public bool IsValid => Errors.Count == 0;

    private ScriptParseResult(IReadOnlyList<ScriptCommand> commands, IReadOnlyList<ScriptError> errors)
    {
        Commands = commands;
        Errors = errors;
    }

    public static ScriptParseResult Success(List<ScriptCommand> commands) => new(commands, new List<ScriptError>());
    public static ScriptParseResult Failure(List<ScriptError> errors) => new(new List<ScriptCommand>(), errors);
}