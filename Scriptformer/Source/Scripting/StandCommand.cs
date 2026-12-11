using Scriptformer.Gameplay;

namespace Scriptformer.Scripting;

/// <summary>&lt;stand/&gt; : se relever (instantané). Sans effet s'il y a un plafond au-dessus.</summary>
public class StandCommand : ScriptCommand
{
    /// <summary>Crée la commande à partir de la ligne de sa balise.</summary>
    public StandCommand(int lineNumber) : base(lineNumber) { }

    /// <summary>Relève le personnage, puis répond FinishedInstantly : la commande suivante démarre dans la même frame.</summary>
    public override CommandStatus Step(GameWorld world)
    {
        world.PlayerStand();
        return CommandStatus.FinishedInstantly;
    }

    /// <summary>Redonne la balise XML de la commande.</summary>
    public override string ToString() => "<stand/>";
}