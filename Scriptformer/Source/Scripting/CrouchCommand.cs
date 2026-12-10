using Scriptformer.Gameplay;

namespace Scriptformer.Scripting;

/// <summary>&lt;crouch/&gt; : se baisser (instantané). Il reste baissé jusqu'à &lt;stand/&gt;.</summary>
public class CrouchCommand : ScriptCommand
{
    public CrouchCommand(int lineNumber) : base(lineNumber) { }

    public override CommandStatus Step(GameWorld world)
    {
        world.PlayerCrouch();
        return CommandStatus.FinishedInstantly;
    }

    public override string ToString() => "<crouch/>";
}