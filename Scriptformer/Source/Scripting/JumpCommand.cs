using Scriptformer.Gameplay;

namespace Scriptformer.Scripting;

/// <summary>
/// &lt;jump/&gt; : lance un saut. La commande est instantanée : la suivante démarre dans la même frame,
/// ce qui permet &lt;jump/&gt; puis &lt;right distance="2"/&gt; pour sauter vers la droite.
/// Sans effet si le personnage est déjà en l'air ou baissé.
/// </summary>
public class JumpCommand : ScriptCommand
{
    /// <summary>Crée la commande à partir de la ligne de sa balise.</summary>
    public JumpCommand(int lineNumber) : base(lineNumber) { }

    /// <summary>Lance un saut, puis répond FinishedInstantly : la commande suivante démarre dans la même frame.</summary>
    public override CommandStatus Step(GameWorld world)
    {
        world.PlayerJump();
        return CommandStatus.FinishedInstantly;
    }

    /// <summary>Redonne la balise XML de la commande.</summary>
    public override string ToString() => "<jump/>";
}