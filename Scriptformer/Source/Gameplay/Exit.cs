using Scriptformer.Models;

namespace Scriptformer.Gameplay;

/// <summary>La sortie : la toucher vivant termine immédiatement le niveau (cf. spécification, section 7).</summary>
public class Exit
{
    public string Id { get; }
    public Bounds Bounds { get; }

    public Exit(ExitData data)
    {
        Id = data.Id;
        Bounds = new Bounds(data.X, data.Y, data.Width, data.Height);
    }

    public bool IsReachedBy(Player player) => !player.IsDead && Bounds.Intersects(player.Bounds);
}