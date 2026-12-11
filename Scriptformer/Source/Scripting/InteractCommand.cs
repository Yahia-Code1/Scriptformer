using Scriptformer.Gameplay;

namespace Scriptformer.Scripting;

/// <summary>&lt;interact/&gt; : détruire le générateur s'il est assez proche, sinon rien (instantané).</summary>
public class InteractCommand : ScriptCommand
{
    /// <summary>Crée la commande à partir de la ligne de sa balise.</summary>
    public InteractCommand(int lineNumber) : base(lineNumber) { }

    /// <summary>Essaie de détruire le générateur, puis répond FinishedInstantly : la commande suivante démarre dans la même frame.</summary>
    public override CommandStatus Step(GameWorld world)
    {
        world.PlayerInteract();
        return CommandStatus.FinishedInstantly;
    }

    /// <summary>Redonne la balise XML de la commande.</summary>
    public override string ToString() => "<interact/>";
}