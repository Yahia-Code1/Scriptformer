using System;

namespace Scriptformer.Gameplay;

/// <summary>
/// Le personnage contrôlé par le script.
/// Toutes les distances sont en cases, toutes les vitesses en cases PAR FRAME
/// (le jeu tourne à 60 frames par seconde, cf. spécification).
/// Le Player ne sait pas QUELLE commande s'exécute : il offre des actions
/// (marcher, sauter, se baisser...) que le moteur de script appellera.
/// </summary>
public class Player
{
    // ---------- Réglages  ----------
    /// <summary>Largeur du personnage, en cases.</summary>
    public const float Width = 1f;
    public const float StandingHeight = 2f;           // debout : 2 cases, comme la sortie et le générateur
    public const float CrouchingHeight = 1f;          // baissé : 1 case
    public const float WalkSpeed = 4f / 60f;          // 4 cases par seconde
    public const float JumpHeight = 3.5f;             // hauteur du saut, en cases
    public const int JumpRiseFrames = 30;             // durée de la montée (0,5 s)
    public const float MaxFallSpeed = 0.5f;           // < 1 case/frame : on ne peut pas traverser une case

    // Calculés à partir de la hauteur et de la durée voulues :
    // pour monter de h en t frames avec une gravité g constante : v0 = 2h/t et g = v0/t
    /// <summary>Vitesse verticale au moment du saut, calculée pour atteindre JumpHeight en JumpRiseFrames frames.</summary>
    public const float JumpSpeed = 2f * JumpHeight / JumpRiseFrames;
    /// <summary>Accélération vers le bas à chaque frame, calculée à partir du saut.</summary>
    public const float Gravity = JumpSpeed / JumpRiseFrames;

    private const float Epsilon = 0.001f;
    private const float MaxStep = 0.5f;               // plus grand pas horizontal sans risque de traverser un mur

    // ---------- État ----------
    private readonly float _startX;
    private readonly float _startBottom;              // le bas des pieds au départ

    /// <summary>Position horizontale du bord gauche, en cases.</summary>
    public float X { get; private set; }
    public float Y { get; private set; }              // haut du personnage (Y vers le bas)
    /// <summary>Hauteur actuelle : 2 cases debout, 1 case baissé.</summary>
    public float Height { get; private set; }
    public float VelocityY { get; private set; }      // > 0 : il descend
    /// <summary>Vrai si le personnage est posé sur du solide.</summary>
    public bool IsOnGround { get; private set; }
    /// <summary>Vrai si le personnage est baissé.</summary>
    public bool IsCrouching { get; private set; }
    /// <summary>Vrai si le personnage est mort.</summary>
    public bool IsDead { get; private set; }

    /// <summary>Le rectangle occupé par le personnage, pour les collisions.</summary>
    public Bounds Bounds => new(X, Y, Width, Height);
    /// <summary>Vrai si le personnage est en l'air (saut ou chute).</summary>
    public bool IsInAir => !IsOnGround;

    /// <summary>
    /// startX, startY : la case de départ lue dans le niveau (playerStart).
    /// Le personnage a les pieds en bas de cette case.
    /// </summary>
    public Player(int startX, int startY)
    {
        _startX = startX;
        _startBottom = startY + 1;
        Reset();
    }

    /// <summary>Remet le personnage dans son état de départ (après une mort ou un Reset).</summary>
    public void Reset()
    {
        Height = StandingHeight;
        X = _startX;
        Y = _startBottom - Height;
        VelocityY = 0;
        IsOnGround = false;           // GameWorld.Reset appelle ensuite DetectGround
        IsCrouching = false;
        IsDead = false;
    }

    // ================= Actions (appelées par les commandes) =================

    /// <summary>
    /// Essaie de se déplacer horizontalement de dx cases (négatif = gauche).
    /// S'arrête contre un mur. Renvoie la distance réellement parcourue :
    /// si elle est plus petite que demandé, le personnage est bloqué.
    /// </summary>
    public float MoveHorizontally(float dx, TileGrid grid)
    {
        if (IsDead || dx == 0) return 0;

        // Un grand déplacement est découpé en petits pas d'une demi-case au plus.
        // Sinon, le personnage pourrait passer d'un coup « de l'autre côté » d'un mur.
        float startX = X;
        float remaining = dx;
        while (remaining != 0)
        {
            float step = Math.Clamp(remaining, -MaxStep, MaxStep);
            remaining -= step;
            bool blocked = StepAndCollide(step, grid);
            if (blocked) break;            // un mur : on s'arrête là
        }
        return X - startX;
    }

    /// <summary>Un petit pas horizontal. Renvoie true si un mur a bloqué le personnage.</summary>
    private bool StepAndCollide(float step, TileGrid grid)
    {
        X += step;
        if (!grid.OverlapsSolid(Bounds)) return false;

        if (step > 0)
        {
            // la case qui bloque est celle où se trouve notre bord droit : on se colle à sa gauche
            int blockingColumn = (int)MathF.Floor(X + Width - Epsilon);
            X = blockingColumn - Width;
        }
        else
        {
            // la case qui bloque est celle de notre bord gauche : on se colle à sa droite
            int blockingColumn = (int)MathF.Floor(X + Epsilon);
            X = blockingColumn + 1;
        }
        return true;
    }

    /// <summary>Lance un saut. Refusé en l'air (pas de double saut) ou baissé.</summary>
    public bool Jump()
    {
        if (IsDead || !IsOnGround || IsCrouching) return false;
        VelocityY = -JumpSpeed;
        IsOnGround = false;
        return true;
    }

    /// <summary>Se baisse : la zone de collision devient moins haute, les pieds ne bougent pas.</summary>
    public void Crouch()
    {
        if (IsDead || IsCrouching) return;
        ChangeHeight(CrouchingHeight);
        IsCrouching = true;
    }

    /// <summary>
    /// Se relève, seulement s'il y a la place au-dessus.
    /// Renvoie false si un plafond l'en empêche (il reste alors baissé).
    /// </summary>
    public bool Stand(TileGrid grid)
    {
        if (IsDead || !IsCrouching) return true;

        var standingBounds = new Bounds(X, Y + Height - StandingHeight, Width, StandingHeight);
        if (grid.OverlapsSolid(standingBounds)) return false;

        ChangeHeight(StandingHeight);
        IsCrouching = false;
        return true;
    }

    /// <summary>Le personnage meurt : il ne bouge plus jusqu'au prochain Reset.</summary>
    public void Die() => IsDead = true;

    // ================= Physique (appelée une fois par frame) =================
    ///     /// <summary>
    /// Regarde s'il y a un sol solide juste sous les pieds, sans bouger le personnage.
    /// Sert au départ du niveau : sans ça, il se croirait en l'air à la première frame
    /// et un script qui commence par &lt;jump/&gt; ne sauterait pas.
    /// </summary>
    public void DetectGround(TileGrid grid)
    {
        var justBelow = new Bounds(X, Y + 2 * Epsilon, Width, Height);   // on se décale d'un cheveu vers le bas
        IsOnGround = !IsDead && grid.OverlapsSolid(justBelow);
    }
    /// <summary>Applique la gravité, gère l'atterrissage, le plafond et la chute hors du niveau.</summary>
    public void UpdatePhysics(TileGrid grid)
    {
        if (IsDead) return;

        VelocityY = MathF.Min(VelocityY + Gravity, MaxFallSpeed);
        Y += VelocityY;
        IsOnGround = false;

        if (grid.OverlapsSolid(Bounds))
        {
            if (VelocityY > 0)
            {
                // on tombait : on se pose sur la case qui est sous nos pieds
                int groundRow = (int)MathF.Floor(Y + Height - Epsilon);
                Y = groundRow - Height;
                IsOnGround = true;
            }
            else
            {
                // on montait : on se cogne la tête, on se colle sous la case
                int ceilingRow = (int)MathF.Floor(Y + Epsilon);
                Y = ceilingRow + 1;
            }
            VelocityY = 0;
        }

        // tomber sous le bas du niveau = mort (cf. spécification)
        if (Y > grid.Height) Die();
    }

    // garde les pieds au même endroit quand la hauteur change
    private void ChangeHeight(float newHeight)
    {
        Y += Height - newHeight;
        Height = newHeight;
    }
}