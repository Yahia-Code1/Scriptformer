using System.Collections.Generic;
using Scriptformer.Models;

namespace Scriptformer.Gameplay;

/// <summary>État d'une tentative sur le niveau.</summary>
public enum LevelState
{
    Playing,     // la partie est en cours
    Dead,        // le personnage est mort : il faut recommencer
    Completed    // le personnage a atteint la sortie
}

/// <summary>Ce qui a tué le personnage, pour afficher le bon message.</summary>
public enum DeathCause
{
    None,
    Spikes,      // tuile mortelle de la grille
    Creature,
    ElectricTrap,
    Fall         // tombé hors du niveau
}

/// <summary>
/// Le niveau « vivant » : il assemble la grille, le personnage, les créatures,
/// les pièges, le générateur et la sortie, et applique les règles à chaque frame.
///
/// Il est construit à partir des données lues par le LevelLoader (LevelData + TileSetData),
/// mais ne lit jamais de XML lui-même.
///
/// Utilisation, à chaque frame :
///   1. le moteur de script appelle les actions du joueur (MovePlayer, Jump, Crouch...) ;
///   2. puis on appelle Update() une fois.
/// </summary>
public class GameWorld
{
    private readonly List<Creature> _creatures = new();
    private readonly List<Hazard> _hazards = new();

    /// <summary>Identifiant du niveau (attribut id du fichier XML).</summary>
    public string LevelId { get; }
    /// <summary>Nom du niveau, à afficher au joueur.</summary>
    public string LevelName { get; }
    /// <summary>La grille des cases : sol, murs, plateformes et pics.</summary>
    public TileGrid Grid { get; }
    /// <summary>Le personnage.</summary>
    public Player Player { get; }
    /// <summary>Le générateur du niveau, qui alimente les pièges électroniques.</summary>
    public Generator Generator { get; }
    /// <summary>La sortie du niveau.</summary>
    public Exit Exit { get; }
    /// <summary>Les créatures du niveau (lecture seule depuis l'extérieur).</summary>
    public IReadOnlyList<Creature> Creatures => _creatures;
    /// <summary>Les pièges du niveau (lecture seule depuis l'extérieur).</summary>
    public IReadOnlyList<Hazard> Hazards => _hazards;

    /// <summary>État de la tentative : en cours, mort ou réussie.</summary>
    public LevelState State { get; private set; }
    /// <summary>Ce qui a tué le personnage (None s'il est vivant).</summary>
    public DeathCause DeathCause { get; private set; }
    public int Frame { get; private set; }           // nombre de frames depuis le début de la tentative

    /// <summary>Construit le niveau à partir des données lues par le LevelLoader, puis le met dans son état initial.</summary>
    public GameWorld(LevelData level, TileSetData tileset)
    {
        LevelId = level.Id;
        LevelName = level.Name;
        Grid = new TileGrid(level.TileMap, tileset);

        LevelObjectsData objects = level.Objects;
        Player = new Player(objects.PlayerStart.X, objects.PlayerStart.Y);
        Generator = new Generator(objects.Generator);
        Exit = new Exit(objects.Exit);

        foreach (CreatureData c in objects.Creatures)
            _creatures.Add(new Creature(c));

        // tous les pièges du niveau sont reliés au générateur du niveau
        foreach (HazardData h in objects.Hazards)
            _hazards.Add(new Hazard(h, Generator));

        Reset();
    }

    // ================= Actions du joueur (appelées par le moteur de script) =================
    // Elles ne font rien si la tentative est terminée (mort ou sortie atteinte).

    /// <summary>Déplacement horizontal ; renvoie la distance réellement parcourue.</summary>
    public float MovePlayer(float dx) => State == LevelState.Playing ? Player.MoveHorizontally(dx, Grid) : 0;

    /// <summary>Commande jump : renvoie true si le saut a démarré (refusé en l'air ou baissé).</summary>
    public bool PlayerJump() => State == LevelState.Playing && Player.Jump();

    /// <summary>Commande crouch : le personnage se baisse.</summary>
    public void PlayerCrouch() { if (State == LevelState.Playing) Player.Crouch(); }

    /// <summary>Commande stand : renvoie true si le personnage a pu se relever (refusé sous un plafond).</summary>
    public bool PlayerStand() => State == LevelState.Playing && Player.Stand(Grid);

    /// <summary>Commande interact : renvoie true si le générateur vient d'être détruit.</summary>
    public bool PlayerInteract() => State == LevelState.Playing && Generator.TryDestroy(Player);

    // ================= Une frame de jeu =================

    /// <summary>
    /// Fait avancer le monde d'une frame : physique du personnage, créatures,
    /// puis vérification de la mort et de la sortie.
    /// </summary>
    public void Update()
    {
        if (State != LevelState.Playing) return;
        Frame++;

        // 1. Tout le monde bouge
        Player.UpdatePhysics(Grid);
        foreach (Creature c in _creatures)
            c.Update();

        // 2. Le personnage est-il mort ? (on note la première cause trouvée)
        DeathCause cause = FindDeathCause();
        if (cause != DeathCause.None)
        {
            Player.Die();
            DeathCause = cause;
            State = LevelState.Dead;
            return;
        }

        // 3. A-t-il atteint la sortie ?
        if (Exit.IsReachedBy(Player))
            State = LevelState.Completed;
    }

    private DeathCause FindDeathCause()
    {
        if (Player.IsDead) return DeathCause.Fall;              // UpdatePhysics le tue s'il sort du niveau
        if (Grid.OverlapsLethal(Player.Bounds)) return DeathCause.Spikes;

        foreach (Creature c in _creatures)
            if (c.Bounds.Intersects(Player.Bounds)) return DeathCause.Creature;

        foreach (Hazard h in _hazards)
            if (h.Kills(Player)) return DeathCause.ElectricTrap;

        return DeathCause.None;
    }

    /// <summary>
    /// Remet le niveau dans son état initial : personnage, créatures et générateur
    /// (cf. spécification, section 5 « Mort et nouvelle tentative »).
    /// </summary>
    public void Reset()
    {
        Player.Reset();
        Player.DetectGround(Grid);      // posé au sol dès la frame 0
        foreach (Creature c in _creatures) c.Reset();
        Generator.Reset();

        State = LevelState.Playing;
        DeathCause = DeathCause.None;
        Frame = 0;
    }
}