using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Xml;
using System.Xml.Schema;
using Scriptformer.Models;

namespace Scriptformer.Loaders;

/// <summary>
/// Charge un niveau et son jeu de tuiles depuis les fichiers XML.
/// Les deux documents sont validés avec leur schéma XSD avant d'être lus.
/// </summary>
public sealed class LevelLoader
{
    private const string LevelNamespace = "http://www.example.org/level";
    private const string TilesetNamespace = "http://www.example.org/tileset";

    private readonly string _levelSchemaPath;
    private readonly string _tilesetSchemaPath;

    public LevelLoader(string levelSchemaPath, string tilesetSchemaPath)
    {
        _levelSchemaPath = GetExistingFilePath(levelSchemaPath, nameof(levelSchemaPath));
        _tilesetSchemaPath = GetExistingFilePath(tilesetSchemaPath, nameof(tilesetSchemaPath));
    }

    /// <summary>
    /// Charge le fichier XML d'un niveau et le jeu de tuiles indiqué par ce niveau.
    /// Renvoie les deux modèles de données après la validation et les vérifications de cohérence.
    /// </summary>
    public (LevelData Level, TileSetData Tileset) Load(string levelPath)
    {
        string fullLevelPath = GetExistingFilePath(levelPath, nameof(levelPath));

        ValidateXml(fullLevelPath, _levelSchemaPath, LevelNamespace);
        LevelData level = ReadLevel(fullLevelPath);

        string tilesetPath = ResolveRelativePath(fullLevelPath, level.TilesetPath);
        ValidateXml(tilesetPath, _tilesetSchemaPath, TilesetNamespace);
        TileSetData tileset = ReadTileset(tilesetPath);

        ValidateConsistency(level, tileset);

        return (level, tileset);
    }

    private static void ValidateXml(string xmlPath, string xsdPath, string targetNamespace)
    {
        var errors = new List<string>();
        var schemas = new XmlSchemaSet();
        schemas.Add(targetNamespace, xsdPath);
        schemas.Compile();

        var settings = new XmlReaderSettings
        {
            ValidationType = ValidationType.Schema,
            Schemas = schemas,
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        };

        settings.ValidationEventHandler += (_, args) =>
        {
            if (args.Severity == XmlSeverityType.Error)
            {
                errors.Add(args.Message);
            }
        };

        using XmlReader reader = XmlReader.Create(xmlPath, settings);
        while (reader.Read())
        {
            // Lire tout le document déclenche la validation avec le schéma.
        }

        if (errors.Count > 0)
        {
            string details = string.Join(Environment.NewLine, errors);
            throw new InvalidDataException(
                $"XML validation failed for '{xmlPath}':{Environment.NewLine}{details}");
        }
    }

    private static LevelData ReadLevel(string levelPath)
    {
        using XmlReader reader = XmlReader.Create(levelPath, CreateReaderSettings());
        reader.MoveToContent();

        if (reader.LocalName != "level")
        {
            throw new InvalidDataException("The document root must be 'level'.");
        }

        var level = new LevelData
        {
            Id = GetRequiredAttribute(reader, "id"),
            Name = GetRequiredAttribute(reader, "name"),
            TilesetPath = GetRequiredAttribute(reader, "tileset")
        };

        if (reader.IsEmptyElement)
        {
            throw new InvalidDataException("The level cannot be empty.");
        }

        reader.ReadStartElement();

        while (reader.MoveToContent() == XmlNodeType.Element)
        {
            switch (reader.LocalName)
            {
                case "tileMap":
                    level.TileMap = ReadTileMap(reader);
                    break;

                case "objects":
                    level.Objects = ReadObjects(reader);
                    break;

                default:
                    throw new InvalidDataException(
                        $"Unexpected element '{reader.LocalName}' in level.");
            }
        }

        reader.ReadEndElement();
        return level;
    }

    private static TileMapData ReadTileMap(XmlReader reader)
    {
        var tileMap = new TileMapData
        {
            Width = GetIntAttribute(reader, "width"),
            Height = GetIntAttribute(reader, "height"),
            TileSize = GetIntAttribute(reader, "tileSize")
        };

        if (reader.IsEmptyElement)
        {
            throw new InvalidDataException("The tileMap cannot be empty.");
        }

        reader.ReadStartElement();

        while (reader.MoveToContent() == XmlNodeType.Element)
        {
            if (reader.LocalName != "layer")
            {
                throw new InvalidDataException(
                    $"Unexpected element '{reader.LocalName}' inside tileMap.");
            }

            tileMap.Layers.Add(ReadLayer(reader));
        }

        reader.ReadEndElement();
        return tileMap;
    }

    private static TileLayerData ReadLayer(XmlReader reader)
    {
        var layer = new TileLayerData
        {
            Name = GetRequiredAttribute(reader, "name")
        };

        if (reader.IsEmptyElement)
        {
            throw new InvalidDataException($"Layer '{layer.Name}' cannot be empty.");
        }

        reader.ReadStartElement();

        while (reader.MoveToContent() == XmlNodeType.Element)
        {
            if (reader.LocalName != "row")
            {
                throw new InvalidDataException(
                    $"Unexpected element '{reader.LocalName}' inside layer '{layer.Name}'.");
            }

            string rowText = reader.ReadElementContentAsString();
            layer.Rows.Add(ParseTileRow(rowText));
        }

        reader.ReadEndElement();
        return layer;
    }

    private static List<int> ParseTileRow(string rowText)
    {
        string[] values = rowText.Split(
            new[] { ' ', '\t', '\r', '\n' },
            StringSplitOptions.RemoveEmptyEntries);

        var row = new List<int>(values.Length);

        foreach (string value in values)
        {
            row.Add(int.Parse(value, NumberStyles.Integer, CultureInfo.InvariantCulture));
        }

        return row;
    }

    private static LevelObjectsData ReadObjects(XmlReader reader)
    {
        var objects = new LevelObjectsData();

        if (reader.IsEmptyElement)
        {
            throw new InvalidDataException("The objects element cannot be empty.");
        }

        reader.ReadStartElement();

        while (reader.MoveToContent() == XmlNodeType.Element)
        {
            switch (reader.LocalName)
            {
                case "playerStart":
                    objects.PlayerStart = ReadPlayerStart(reader);
                    break;

                case "creatures":
                    objects.Creatures = ReadCreatures(reader);
                    break;

                case "hazards":
                    objects.Hazards = ReadHazards(reader);
                    break;

                case "generator":
                    objects.Generator = ReadGenerator(reader);
                    break;

                case "exit":
                    objects.Exit = ReadExit(reader);
                    break;

                default:
                    throw new InvalidDataException(
                        $"Unexpected element '{reader.LocalName}' inside objects.");
            }
        }

        reader.ReadEndElement();
        return objects;
    }

    private static PlayerStartData ReadPlayerStart(XmlReader reader)
    {
        var playerStart = new PlayerStartData
        {
            X = GetIntAttribute(reader, "x"),
            Y = GetIntAttribute(reader, "y")
        };

        reader.Skip();
        return playerStart;
    }

    private static List<CreatureData> ReadCreatures(XmlReader reader)
    {
        var creatures = new List<CreatureData>();

        if (reader.IsEmptyElement)
        {
            reader.Read();
            return creatures;
        }

        reader.ReadStartElement();

        while (reader.MoveToContent() == XmlNodeType.Element)
        {
            if (reader.LocalName != "creature")
            {
                throw new InvalidDataException(
                    $"Unexpected element '{reader.LocalName}' inside creatures.");
            }

            creatures.Add(ReadCreature(reader));
        }

        reader.ReadEndElement();
        return creatures;
    }

    private static CreatureData ReadCreature(XmlReader reader)
    {
        string directionText = GetRequiredAttribute(reader, "initialDirection");
        if (!Enum.TryParse(directionText, ignoreCase: true, out Direction direction))
        {
            throw new InvalidDataException($"Unknown creature direction '{directionText}'.");
        }

        var creature = new CreatureData
        {
            Id = GetRequiredAttribute(reader, "id"),
            X = GetIntAttribute(reader, "x"),
            Y = GetIntAttribute(reader, "y"),
            Width = GetIntAttribute(reader, "width"),
            Height = GetIntAttribute(reader, "height"),
            PatrolStartX = GetIntAttribute(reader, "patrolStartX"),
            PatrolEndX = GetIntAttribute(reader, "patrolEndX"),
            SpeedCellsPerSecond = GetFloatAttribute(reader, "speedCellsPerSecond"),
            InitialDirection = direction
        };

        reader.Skip();
        return creature;
    }

    private static List<HazardData> ReadHazards(XmlReader reader)
    {
        var hazards = new List<HazardData>();

        if (reader.IsEmptyElement)
        {
            reader.Read();
            return hazards;
        }

        reader.ReadStartElement();

        while (reader.MoveToContent() == XmlNodeType.Element)
        {
            if (reader.LocalName != "hazard")
            {
                throw new InvalidDataException(
                    $"Unexpected element '{reader.LocalName}' inside hazards.");
            }

            hazards.Add(ReadHazard(reader));
        }

        reader.ReadEndElement();
        return hazards;
    }

    private static HazardData ReadHazard(XmlReader reader)
    {
        string typeText = GetRequiredAttribute(reader, "type");
        if (!Enum.TryParse(typeText, ignoreCase: true, out HazardType type))
        {
            throw new InvalidDataException($"Unknown hazard type '{typeText}'.");
        }

        var hazard = new HazardData
        {
            Id = GetRequiredAttribute(reader, "id"),
            Type = type,
            X = GetIntAttribute(reader, "x"),
            Y = GetIntAttribute(reader, "y"),
            Width = GetIntAttribute(reader, "width"),
            Height = GetIntAttribute(reader, "height")
        };

        reader.Skip();
        return hazard;
    }

    private static GeneratorData ReadGenerator(XmlReader reader)
    {
        var generator = new GeneratorData
        {
            Id = GetRequiredAttribute(reader, "id"),
            X = GetIntAttribute(reader, "x"),
            Y = GetIntAttribute(reader, "y"),
            Width = GetIntAttribute(reader, "width"),
            Height = GetIntAttribute(reader, "height")
        };

        reader.Skip();
        return generator;
    }

    private static ExitData ReadExit(XmlReader reader)
    {
        var exit = new ExitData
        {
            Id = GetRequiredAttribute(reader, "id"),
            X = GetIntAttribute(reader, "x"),
            Y = GetIntAttribute(reader, "y"),
            Width = GetIntAttribute(reader, "width"),
            Height = GetIntAttribute(reader, "height")
        };

        reader.Skip();
        return exit;
    }

    private static TileSetData ReadTileset(string tilesetPath)
    {
        using XmlReader reader = XmlReader.Create(tilesetPath, CreateReaderSettings());
        reader.MoveToContent();

        if (reader.LocalName != "tileset")
        {
            throw new InvalidDataException("The document root must be 'tileset'.");
        }

        var tileset = new TileSetData
        {
            Id = GetRequiredAttribute(reader, "id"),
            Name = GetRequiredAttribute(reader, "name")
        };

        if (reader.IsEmptyElement)
        {
            throw new InvalidDataException("The tileset cannot be empty.");
        }

        reader.ReadStartElement();

        while (reader.MoveToContent() == XmlNodeType.Element)
        {
            if (reader.LocalName != "tile")
            {
                throw new InvalidDataException(
                    $"Unexpected element '{reader.LocalName}' inside tileset.");
            }

            string collisionText = GetRequiredAttribute(reader, "collision");
            if (!Enum.TryParse(collisionText, ignoreCase: true, out TileCollision collision))
            {
                throw new InvalidDataException($"Unknown tile collision '{collisionText}'.");
            }

            var tile = new TileDefinition
            {
                Id = GetIntAttribute(reader, "id"),
                Name = GetRequiredAttribute(reader, "name"),
                Collision = collision
            };

            tileset.Tiles.Add(tile);
            reader.Skip();
        }

        reader.ReadEndElement();
        return tileset;
    }

    private static void ValidateConsistency(LevelData level, TileSetData tileset)
    {
        var tileIds = new HashSet<int>();
        foreach (TileDefinition tile in tileset.Tiles)
        {
            tileIds.Add(tile.Id);
        }

        TileMapData map = level.TileMap;

        foreach (TileLayerData layer in map.Layers)
        {
            if (layer.Rows.Count != map.Height)
            {
                throw new InvalidDataException(
                    $"Layer '{layer.Name}' has {layer.Rows.Count} rows; expected {map.Height}.");
            }

            for (int rowIndex = 0; rowIndex < layer.Rows.Count; rowIndex++)
            {
                List<int> row = layer.Rows[rowIndex];

                if (row.Count != map.Width)
                {
                    throw new InvalidDataException(
                        $"Layer '{layer.Name}', row {rowIndex} has {row.Count} cells; expected {map.Width}.");
                }

                foreach (int tileId in row)
                {
                    if (!tileIds.Contains(tileId))
                    {
                        throw new InvalidDataException(
                            $"Tile ID {tileId} in layer '{layer.Name}' does not exist in the tileset.");
                    }
                }
            }
        }

        CheckPosition(level.Objects.PlayerStart.X, level.Objects.PlayerStart.Y,
            1, 1, map.Width, map.Height, "playerStart");

        foreach (CreatureData creature in level.Objects.Creatures)
        {
            CheckPosition(creature.X, creature.Y, creature.Width, creature.Height,
                map.Width, map.Height, $"creature '{creature.Id}'");

            if (creature.PatrolStartX > creature.PatrolEndX)
            {
                throw new InvalidDataException(
                    $"Creature '{creature.Id}' has an invalid patrol range.");
            }

            if (creature.PatrolEndX + creature.Width > map.Width ||
                creature.X < creature.PatrolStartX || creature.X > creature.PatrolEndX)
            {
                throw new InvalidDataException(
                    $"Creature '{creature.Id}' has patrol coordinates outside the map or its starting position is outside its patrol range.");
            }
        }

        foreach (HazardData hazard in level.Objects.Hazards)
        {
            CheckPosition(hazard.X, hazard.Y, hazard.Width, hazard.Height,
                map.Width, map.Height, $"hazard '{hazard.Id}'");
        }

        CheckPosition(level.Objects.Generator.X, level.Objects.Generator.Y,
            level.Objects.Generator.Width, level.Objects.Generator.Height,
            map.Width, map.Height, "generator");

        CheckPosition(level.Objects.Exit.X, level.Objects.Exit.Y,
            level.Objects.Exit.Width, level.Objects.Exit.Height,
            map.Width, map.Height, "exit");
    }

    private static void CheckPosition(
        int x, int y, int width, int height,
        int mapWidth, int mapHeight, string objectName)
    {
        if (x < 0 || y < 0 || width <= 0 || height <= 0 ||
            (long)x + width > mapWidth || (long)y + height > mapHeight)
        {
            throw new InvalidDataException(
                $"The position or dimensions of {objectName} are outside the level boundaries.");
        }
    }

    private static string ResolveRelativePath(string sourceFilePath, string relativePath)
    {
        string sourceDirectory = Path.GetDirectoryName(sourceFilePath) ?? string.Empty;
        if (string.IsNullOrWhiteSpace(sourceDirectory))
        {
            throw new InvalidDataException("Cannot determine the level file directory.");
        }

        string resolvedPath = Path.GetFullPath(Path.Combine(sourceDirectory, relativePath));
        if (!File.Exists(resolvedPath))
        {
            throw new FileNotFoundException(
                $"The tileset file referenced by the level was not found: '{resolvedPath}'.",
                resolvedPath);
        }

        return resolvedPath;
    }

    private static string GetExistingFilePath(string path, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("A file path is required.", parameterName);
        }

        string fullPath = Path.GetFullPath(path);
        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException($"File not found: '{fullPath}'.", fullPath);
        }

        return fullPath;
    }

    private static string GetRequiredAttribute(XmlReader reader, string attributeName)
    {
        return reader.GetAttribute(attributeName)
               ?? throw new InvalidDataException(
                   $"Required attribute '{attributeName}' is missing on '{reader.LocalName}'.");
    }

    private static int GetIntAttribute(XmlReader reader, string attributeName)
    {
        string value = GetRequiredAttribute(reader, attributeName);
        return int.Parse(value, NumberStyles.Integer, CultureInfo.InvariantCulture);
    }

    private static float GetFloatAttribute(XmlReader reader, string attributeName)
    {
        string value = GetRequiredAttribute(reader, attributeName);
        return float.Parse(value, NumberStyles.Float, CultureInfo.InvariantCulture);
    }

    private static XmlReaderSettings CreateReaderSettings()
    {
        return new XmlReaderSettings
        {
            IgnoreWhitespace = true,
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null
        };
    }
}
