using Scriptformer.Gameplay;

namespace Scriptformer.Scripting;

/// <summary>&lt;interact/&gt; : détruire le générateur s'il est assez proche, sinon rien (instantané).</summary>
public class InteractCommand : ScriptCommand
{
    public InteractCommand(int lineNumber) : base(lineNumber) { }

    public override CommandStatus Step(GameWorld world)
    {
        world.PlayerInteract();
        return CommandStatus.FinishedInstantly;
    }

    public override string ToString() => "<interact/>";
}