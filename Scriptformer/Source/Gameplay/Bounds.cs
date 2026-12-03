namespace Scriptformer.Gameplay;

/// <summary>
/// Un rectangle exprimé en cases (pas en pixels).
/// X, Y = coin haut-gauche ; Y augmente vers le bas, comme à l'écran.
/// </summary>
public readonly record struct Bounds(float X, float Y, float Width, float Height)
{
    public float Right => X + Width;
    public float Bottom => Y + Height;

    /// <summary>Vrai si les deux rectangles se chevauchent (se toucher par un bord ne compte pas).</summary>
    public bool Intersects(Bounds other) =>
        X < other.Right && other.X < Right &&
        Y < other.Bottom && other.Y < Bottom;
}