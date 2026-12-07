using Scriptformer.Models;

namespace Scriptformer.Gameplay;

/// <summary>
/// Un piège placé dans le niveau comme objet (les pics, eux, sont des tuiles de la grille).
/// Un piège électronique est contrôlé par le générateur : il ne tue plus quand le générateur est détruit.
/// </summary>
public class Hazard
{
    private readonly Generator _generator;        // celui qui l'alimente

    public string Id { get; }
    public HazardType Type { get; }
    public Bounds Bounds { get; }

    public Hazard(HazardData data, Generator generator)
    {
        Id = data.Id;
        Type = data.Type;
        Bounds = new Bounds(data.X, data.Y, data.Width, data.Height);
        _generator = generator;
    }

    /// <summary>Un piège électronique n'est actif que tant que son générateur est intact.</summary>
    public bool IsActive => Type != HazardType.Electronic || !_generator.IsDestroyed;

    /// <summary>Vrai si ce piège tue le personnage à cette frame.</summary>
    public bool Kills(Player player) => IsActive && !player.IsDead && Bounds.Intersects(player.Bounds);
}