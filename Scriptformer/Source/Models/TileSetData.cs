using System.Collections.Generic;

namespace Scriptformer.Models;

public class TileSetData
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int TileSize { get; set; }

    public List<TileDefinition> Tiles { get; set; } = new();
}

public class TileDefinition
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public TileCollision Collision { get; set; }
}

public enum TileCollision
{
    None,
    Solid,
    Lethal
}