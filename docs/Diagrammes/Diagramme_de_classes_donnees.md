# Diagramme de classes : données des niveaux

Ces classes contiennent ce qui est lu dans les fichiers XML du niveau (`Data/Levels`) et du jeu de tuiles (`Data/Tiles`).
C'est le `LevelLoader` qui les remplit avec un `XmlReader`, après la validation XSD. Ensuite, `GameWorld` s'en sert pour construire le niveau.
Elles ne contiennent que des données (pas de règles du jeu). Le même diagramme existe en image : `Diagramme_classes_5_donnees_niveau.png`.

```mermaid

classDiagram
    direction TB

    class TileSetData {
        +string Id
        +string Name
        +List~TileDefinition~ Tiles
    }

    class TileDefinition {
        +int Id
        +string Name
        +TileCollision Collision
    }

    class TileCollision {
        <<enumeration>>
        None
        Solid
        Lethal
    }

    class LevelData {
        +string Id
        +string Name
        +string TilesetPath
        +TileMapData TileMap
        +LevelObjectsData Objects
    }

    class TileMapData {
        +int Width
        +int Height
        +int TileSize
        +List~TileLayerData~ Layers
    }

    class TileLayerData {
        +string Name
        +List of List of int Rows
    }

    class LevelObjectsData {
        +PlayerStartData PlayerStart
        +List~CreatureData~ Creatures
        +List~HazardData~ Hazards
        +GeneratorData Generator
        +ExitData Exit
    }

    class PlayerStartData {
        +int X
        +int Y
    }

    class CreatureData {
        +string Id
        +int X
        +int Y
        +int Width
        +int Height
        +int PatrolStartX
        +int PatrolEndX
        +float SpeedCellsPerSecond
        +Direction InitialDirection
    }

    class HazardData {
        +string Id
        +HazardType Type
        +int X
        +int Y
        +int Width
        +int Height
    }

    class GeneratorData {
        +string Id
        +int X
        +int Y
        +int Width
        +int Height
    }

    class ExitData {
        +string Id
        +int X
        +int Y
        +int Width
        +int Height
    }

    class Direction {
        <<enumeration>>
        Left
        Right
    }

    class HazardType {
        <<enumeration>>
        Electronic
    }

    TileSetData "1" *-- "1..*" TileDefinition : Tiles
    TileDefinition --> TileCollision : Collision

    LevelData "1" *-- "1" TileMapData : TileMap
    LevelData "1" *-- "1" LevelObjectsData : Objects

    TileMapData "1" *-- "0..*" TileLayerData : Layers
    LevelObjectsData "1" *-- "1" PlayerStartData : PlayerStart
    LevelObjectsData "1" *-- "0..*" CreatureData : Creatures
    LevelObjectsData "1" *-- "0..*" HazardData : Hazards
    LevelObjectsData "1" *-- "1" GeneratorData : Generator
    LevelObjectsData "1" *-- "1" ExitData : Exit

    CreatureData --> Direction : InitialDirection
    HazardData --> HazardType : Type

```