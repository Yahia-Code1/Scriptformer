
using System.Collections.Generic;

namespace Scriptformer.Models;

public class LevelData
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string TilesetPath { get; set; } = string.Empty;

    public TileMapData TileMap { get; set; } = new();

    public LevelObjectsData Objects { get; set; } = new();
}

public class TileMapData
{
    public int Width { get; set; }

    public int Height { get; set; }

    public int TileSize { get; set; }

    public List<TileLayerData> Layers { get; set; } = new();
}

public class TileLayerData
{
    public string Name { get; set; } = string.Empty;

    // Each inner list represents one row of tile IDs.
    public List<List<int>> Rows { get; set; } = new();
}

public class LevelObjectsData
{
    public PlayerStartData PlayerStart { get; set; } = new();

    public List<CreatureData> Creatures { get; set; } = new();

    public List<HazardData> Hazards { get; set; } = new();

    public GeneratorData Generator { get; set; } = new();

    public ExitData Exit { get; set; } = new();
}

public class PlayerStartData
{
    public int X { get; set; }

    public int Y { get; set; }
}

public class CreatureData
{
    public string Id { get; set; } = string.Empty;

    public int X { get; set; }

    public int Y { get; set; }

    public int Width { get; set; }

    public int Height { get; set; }

    public int PatrolStartX { get; set; }

    public int PatrolEndX { get; set; }

    public float SpeedCellsPerSecond { get; set; }

    public Direction InitialDirection { get; set; }
}

public class HazardData
{
    public string Id { get; set; } = string.Empty;

    public HazardType Type { get; set; }

    public int X { get; set; }

    public int Y { get; set; }

    public int Width { get; set; }

    public int Height { get; set; }
}

public class GeneratorData
{
    public string Id { get; set; } = string.Empty;

    public int X { get; set; }

    public int Y { get; set; }

    public int Width { get; set; }

    public int Height { get; set; }
}

public class ExitData
{
    public string Id { get; set; } = string.Empty;

    public int X { get; set; }

    public int Y { get; set; }

    public int Width { get; set; }

    public int Height { get; set; }
}

public enum Direction
{
    Left,
    Right
}

public enum HazardType
{
    Electronic
}
