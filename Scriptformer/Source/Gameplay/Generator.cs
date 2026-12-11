using Scriptformer.Models;

namespace Scriptformer.Gameplay;

/// <summary>
/// Le générateur du niveau. Le joueur peut le détruire avec &lt;interact/&gt; s'il est assez proche.
/// Une fois détruit, les pièges électroniques du niveau sont désactivés (cf. spécification, section 6).
/// </summary>
public class Generator
{
    /// <summary>Distance maximale (en cases) entre le personnage et le générateur pour interagir.</summary>
    public const float InteractionRange = 1f;

    /// <summary>Identifiant du générateur (attribut id du fichier XML).</summary>
    public string Id { get; }
    public Bounds Bounds { get; }                 // le générateur ne bouge pas
    /// <summary>Vrai une fois le générateur détruit par la commande interact.</summary>
    public bool IsDestroyed { get; private set; }

    /// <summary>Crée le générateur à partir des données du niveau.</summary>
    public Generator(GeneratorData data)
    {
        Id = data.Id;
        Bounds = new Bounds(data.X, data.Y, data.Width, data.Height);
    }

    /// <summary>
    /// Vrai si le personnage est assez proche : on agrandit la zone du générateur
    /// de InteractionRange de chaque côté, et on regarde si le personnage la touche.
    /// </summary>
    public bool IsInReach(Player player)
    {
        var zone = new Bounds(Bounds.X - InteractionRange, Bounds.Y - InteractionRange,
            Bounds.Width + 2 * InteractionRange, Bounds.Height + 2 * InteractionRange);
        return zone.Intersects(player.Bounds);
    }

    /// <summary>
    /// Tentative de destruction (commande interact). Renvoie true si le générateur
    /// vient d'être détruit, false si le personnage est trop loin, mort, ou si c'est déjà fait.
    /// </summary>
    public bool TryDestroy(Player player)
    {
        if (IsDestroyed || player.IsDead || !IsInReach(player)) return false;
        IsDestroyed = true;
        return true;
    }

    /// <summary>Le générateur redevient intact quand le niveau recommence.</summary>
    public void Reset() => IsDestroyed = false;
}