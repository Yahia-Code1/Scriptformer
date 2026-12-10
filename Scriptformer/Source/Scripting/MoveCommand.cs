using System;
using Scriptformer.Gameplay;
using Scriptformer.Models;

namespace Scriptformer.Scripting;

/// <summary>&lt;left distance="n"/&gt; et &lt;right distance="n"/&gt; : marcher de n cases.</summary>
public class MoveCommand : ScriptCommand
{
    private const float Epsilon = 0.0001f;
    private float _remaining;                 // cases qu'il reste à parcourir

    public Direction Direction { get; }
    public int Distance { get; }

    public MoveCommand(Direction direction, int distance, int lineNumber) : base(lineNumber)
    {
        if (distance <= 0)
            throw new ArgumentOutOfRangeException(nameof(distance), "La distance doit être un entier positif.");
        Direction = direction;
        Distance = distance;
        Reset();
    }

    public override void Reset() => _remaining = Distance;

    public override CommandStatus Step(GameWorld world)
    {
        // un pas de marche, sans dépasser ce qu'il reste
        float step = MathF.Min(Player.WalkSpeed, _remaining);
        float sign = Direction == Direction.Right ? 1f : -1f;
        float moved = MathF.Abs(world.MovePlayer(sign * step));
        _remaining -= moved;

        bool blocked = moved < step - Epsilon;    // un obstacle solide l'a arrêté
        bool arrived = _remaining <= Epsilon;
        return blocked || arrived ? CommandStatus.Finished : CommandStatus.Running;
    }

    public override string ToString() =>
        $"<{(Direction == Direction.Right ? "right" : "left")} distance=\"{Distance}\"/>";
}