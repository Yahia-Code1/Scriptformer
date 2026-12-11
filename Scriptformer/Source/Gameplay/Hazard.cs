using Scriptformer.Models;

namespace Scriptformer.Gameplay;

/// <summary>
/// Un piège placé dans le niveau comme objet (les pics, eux, sont des tuiles de la grille).
/// Un piège électronique est contrôlé par le générateur : il ne tue plus quand le générateur est détruit.
/// </summary>
public class Hazard
{
    private readonly Generator _generator;        // celui qui l'alimente

    /// <summary>Identifiant du piège (attribut id du fichier XML).</summary>
    public string Id { get; }
    /// <summary>Type de piège (électronique).</summary>
    public HazardType Type { get; }
    /// <summary>Le rectangle occupé par le piège.</summary>
    public Bounds Bounds { get; }

    /// <summary>Crée le piège et le relie au générateur qui l'alimente.</summary>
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