using Scriptformer.Models;

namespace Scriptformer.Gameplay;

/// <summary>La sortie : la toucher vivant termine immédiatement le niveau (cf. spécification, section 7).</summary>
public class Exit
{
    /// <summary>Identifiant de la sortie (attribut id du fichier XML).</summary>
    public string Id { get; }
    /// <summary>Le rectangle occupé par la sortie.</summary>
    public Bounds Bounds { get; }

    /// <summary>Crée la sortie à partir des données du niveau.</summary>
    public Exit(ExitData data)
    {
        Id = data.Id;
        Bounds = new Bounds(data.X, data.Y, data.Width, data.Height);
    }

    /// <summary>Vrai si le personnage, vivant, touche la sortie.</summary>
    public bool IsReachedBy(Player player) => !player.IsDead && Bounds.Intersects(player.Bounds);
}