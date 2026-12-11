using Scriptformer.Gameplay;

namespace Scriptformer.Scripting;

/// <summary>Ce que répond une commande après avoir agi pendant une frame.</summary>
public enum CommandStatus
{
    Running,            // pas finie : on la rappellera à la frame suivante
    Finished,           // finie, et elle a utilisé cette frame : la suivante démarrera à la frame d'après
    FinishedInstantly   // finie sans prendre de temps : la suivante peut démarrer dans la même frame
}

/// <summary>
/// Une commande du script (une balise XML comme &lt;right distance="3"/&gt;).
/// Elle n'agit sur le jeu qu'à travers les méthodes du GameWorld.
/// </summary>
public abstract class ScriptCommand
{
    /// <summary>Ligne de la balise dans le script, pour les messages et pour surligner la commande en cours.</summary>
    public int LineNumber { get; }

    /// <summary>Constructeur commun à toutes les commandes : retient la ligne de la balise.</summary>
    protected ScriptCommand(int lineNumber)
    {
        LineNumber = lineNumber;
    }

    /// <summary>
    /// Appelée une fois par frame tant que c'est la commande en cours,
    /// AVANT world.Update().
    /// </summary>
    public abstract CommandStatus Step(GameWorld world);

    /// <summary>Remet la commande à zéro pour une nouvelle tentative (rien à faire par défaut).</summary>
    public virtual void Reset() { }
}