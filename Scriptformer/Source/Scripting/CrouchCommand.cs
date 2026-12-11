using Scriptformer.Gameplay;

namespace Scriptformer.Scripting;

/// <summary>&lt;crouch/&gt; : se baisser (instantané). Il reste baissé jusqu'à &lt;stand/&gt;.</summary>
public class CrouchCommand : ScriptCommand
{
    /// <summary>Crée la commande à partir de la ligne de sa balise.</summary>
    public CrouchCommand(int lineNumber) : base(lineNumber) { }

    /// <summary>Baisse le personnage, puis répond FinishedInstantly : la commande suivante démarre dans la même frame.</summary>
    public override CommandStatus Step(GameWorld world)
    {
        world.PlayerCrouch();
        return CommandStatus.FinishedInstantly;
    }

    /// <summary>Redonne la balise XML de la commande.</summary>
    public override string ToString() => "<crouch/>";
}