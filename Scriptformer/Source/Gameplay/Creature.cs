using System;
using Scriptformer.Models;

namespace Scriptformer.Gameplay;

/// <summary>
/// Une créature qui patrouille horizontalement, à vitesse constante, entre deux colonnes.
/// Son mouvement ne dépend que du temps : il est identique à chaque tentative (cf. spécification).
/// Elle ne subit pas la gravité et ne s'occupe pas du personnage : c'est le monde (GameWorld)
/// qui vérifiera si elle le touche.
/// </summary>
public class Creature
{
    private const int FramesPerSecond = 60;

    // ---------- Données de départ (lues dans le niveau, ne changent jamais) ----------
    private readonly float _speedCellsPerSecond;
    private readonly float _startDistance;        // où en est la créature dans son aller-retour au départ

    // ---------- Horloge ----------
    private int _frame;                           // nombre de frames depuis le départ

    /// <summary>Identifiant de la créature (attribut id du fichier XML).</summary>
    public string Id { get; }
    /// <summary>Largeur, en cases.</summary>
    public float Width { get; }
    /// <summary>Hauteur, en cases.</summary>
    public float Height { get; }
    public float Y { get; }                       // pas de mouvement vertical
    public float SpeedPerFrame { get; }           // en cases par frame
    public float MinX { get; }                    // position la plus à gauche du bord gauche
    public float MaxX { get; }                    // position la plus à droite du bord gauche

    // ---------- État (change à chaque frame) ----------
    /// <summary>Position horizontale actuelle du bord gauche, en cases.</summary>
    public float X { get; private set; }
    /// <summary>Sens de marche actuel (gauche ou droite).</summary>
    public Direction Direction { get; private set; }

    /// <summary>Le rectangle occupé par la créature, pour les collisions.</summary>
    public Bounds Bounds => new(X, Y, Width, Height);

    /// <summary>Crée la créature à partir des données du niveau. Refuse une patrouille incohérente.</summary>
    public Creature(CreatureData data)
    {
        if (data.PatrolEndX < data.PatrolStartX)
            throw new ArgumentException(
                $"Créature '{data.Id}' : patrolEndX ({data.PatrolEndX}) est avant patrolStartX ({data.PatrolStartX}).");

        Id = data.Id;
        Width = data.Width;
        Height = data.Height;
        Y = data.Y;
        SpeedPerFrame = data.SpeedCellsPerSecond / FramesPerSecond;

        // patrolStartX et patrolEndX sont les positions extrêmes du BORD GAUCHE de la créature
        // (même interprétation que le LevelLoader, qui refuse x > patrolEndX).
        MinX = data.PatrolStartX;
        MaxX = data.PatrolEndX;
        if (data.X < MinX || data.X > MaxX)
            throw new ArgumentException(
                $"Créature '{data.Id}' : sa position de départ x={data.X} est en dehors de sa patrouille [{MinX} ; {MaxX}].");

        _speedCellsPerSecond = data.SpeedCellsPerSecond;

        // Un aller-retour complet = aller de MinX à MaxX, puis revenir.
        // On repère la créature par la distance déjà parcourue dans cet aller-retour.
        float range = MaxX - MinX;
        _startDistance = data.InitialDirection == Direction.Right
            ? data.X - MinX                        // dans l'aller
            : range + (MaxX - data.X);             // dans le retour
        Reset();
    }

    /// <summary>Remet la créature à sa position et dans sa direction de départ.</summary>
    public void Reset()
    {
        _frame = 0;
        PlaceAtCurrentTime();
    }

    /// <summary>Avance d'une frame. Fait demi-tour en arrivant au bout de sa patrouille.</summary>
    public void Update()
    {
        _frame++;
        PlaceAtCurrentTime();
    }

    /// <summary>
    /// Calcule la position à partir du temps écoulé, au lieu d'additionner des petits pas :
    /// additionner 1/60 cent vingt fois ne donne pas exactement 2 (erreurs d'arrondi),
    /// alors que 120 × 1 / 60 donne exactement 2.
    /// </summary>
    private void PlaceAtCurrentTime()
    {
        float range = MaxX - MinX;
        if (range == 0) { X = MinX; return; }             // patrouille d'une seule position : immobile

        double travelled = (double)_frame * _speedCellsPerSecond / FramesPerSecond;
        double d = (_startDistance + travelled) % (2 * range);   // % : on boucle sur l'aller-retour

        if (d < range)
        {
            X = MinX + (float)d;                         // aller : vers la droite
            Direction = Direction.Right;
        }
        else
        {
            X = MaxX - (float)(d - range);               // retour : vers la gauche
            Direction = Direction.Left;
        }
    }
}