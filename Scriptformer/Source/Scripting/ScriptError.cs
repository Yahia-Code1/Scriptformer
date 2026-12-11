namespace Scriptformer.Scripting;

/// <summary>Une erreur trouvée dans le script du joueur (Line = 0 si la ligne est inconnue).</summary>
public readonly record struct ScriptError(int Line, string Message)
{
    /// <summary>Le message prêt à afficher : « Ligne n : message ».</summary>
    public override string ToString() => Line > 0 ? $"Ligne {Line} : {Message}" : Message;
}