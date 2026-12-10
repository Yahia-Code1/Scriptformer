using Scriptformer.Gameplay;

namespace Scriptformer.Scripting;

/// <summary>&lt;stand/&gt; : se relever (instantané). Sans effet s'il y a un plafond au-dessus.</summary>
public class StandCommand : ScriptCommand
{
    public StandCommand(int lineNumber) : base(lineNumber) { }

    public override CommandStatus Step(GameWorld world)
    {
        world.PlayerStand();
        return CommandStatus.FinishedInstantly;
    }

    public override string ToString() => "<stand/>";
}