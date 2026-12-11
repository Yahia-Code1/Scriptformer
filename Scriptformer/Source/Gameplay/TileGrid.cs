using System;
using System.Collections.Generic;
using Scriptformer.Models;

namespace Scriptformer.Gameplay;

/// <summary>
/// La grille du niveau, prête pour le jeu : pour chaque case, on sait si elle est
/// vide, solide (on ne peut pas la traverser) ou mortelle.
/// Construite une seule fois à partir de LevelData.TileMap et du tileset.
/// </summary>
public class TileGrid
{
    // petite marge pour qu'un objet posé exactement sur une case ne "déborde" pas sur la suivante
    private const float Epsilon = 0.001f;

    private readonly TileCollision[,] _cells;   // [ligne, colonne] = [y, x]

    /// <summary>Largeur de la grille, en cases.</summary>
    public int Width { get; }
    /// <summary>Hauteur de la grille, en cases.</summary>
    public int Height { get; }
    public int TileSize { get; }                // en pixels (32), utile seulement pour l'affichage

    /// <summary>Construit la grille à partir de la carte et du tileset lus dans les fichiers XML. Si plusieurs couches se superposent, la collision la plus forte l'emporte.</summary>
    public TileGrid(TileMapData map, TileSetData tileset)
    {
        Width = map.Width;
        Height = map.Height;
        TileSize = map.TileSize;
        _cells = new TileCollision[Height, Width];

        // 1. Le tileset dit, pour chaque numéro de tuile, son type de collision.
        var collisionParId = new Dictionary<int, TileCollision>();
        foreach (TileDefinition tile in tileset.Tiles)
            collisionParId[tile.Id] = tile.Collision;

        // 2. On parcourt chaque couche, chaque ligne, chaque case.
        foreach (TileLayerData layer in map.Layers)
        {
            for (int y = 0; y < layer.Rows.Count && y < Height; y++)
            {
                List<int> row = layer.Rows[y];
                for (int x = 0; x < row.Count && x < Width; x++)
                {
                    int id = row[x];
                    if (!collisionParId.TryGetValue(id, out TileCollision collision))
                        throw new ArgumentException(
                            $"Couche '{layer.Name}', ligne {y}, colonne {x} : la tuile {id} n'existe pas dans le tileset.");

                    // Si plusieurs couches se superposent, la plus contraignante gagne :
                    // Lethal (2) > Solid (1) > None (0).
                    if (collision > _cells[y, x])
                        _cells[y, x] = collision;
                }
            }
        }
    }

    /// <summary>Type de collision d'une case. En dehors de la grille : vide.</summary>
    public TileCollision GetCollision(int x, int y)
    {
        if (x < 0 || x >= Width || y < 0 || y >= Height) return TileCollision.None;
        return _cells[y, x];
    }

    /// <summary>Vrai si la case (x, y) bloque le personnage (sol, mur, plateforme).</summary>
    public bool IsSolid(int x, int y) => GetCollision(x, y) == TileCollision.Solid;
    /// <summary>Vrai si la case (x, y) tue le personnage (pics).</summary>
    public bool IsLethal(int x, int y) => GetCollision(x, y) == TileCollision.Lethal;

    /// <summary>Vrai si le rectangle recouvre au moins une case solide.</summary>
    public bool OverlapsSolid(Bounds b) => Overlaps(b, TileCollision.Solid);

    /// <summary>Vrai si le rectangle recouvre au moins une case mortelle.</summary>
    public bool OverlapsLethal(Bounds b) => Overlaps(b, TileCollision.Lethal);

    private bool Overlaps(Bounds b, TileCollision type)
    {
        // les cases recouvertes vont de la colonne du bord gauche à celle du bord droit
        int x0 = (int)MathF.Floor(b.X + Epsilon);
        int x1 = (int)MathF.Floor(b.Right - Epsilon);
        int y0 = (int)MathF.Floor(b.Y + Epsilon);
        int y1 = (int)MathF.Floor(b.Bottom - Epsilon);

        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                if (GetCollision(x, y) == type)
                    return true;
        return false;
    }
}