```mermaid
classDiagram
LevelData *-- TileMapData
LevelData *-- LevelObjectsData
TileMapData *-- TileLayerData
LevelObjectsData *-- PlayerStartData
LevelObjectsData *-- CreatureData
LevelObjectsData *-- HazardData
LevelObjectsData *-- GeneratorData
LevelObjectsData *-- ExitData
TileSetData *-- TileDefinition
TileDefinition --> TileCollision
CreatureData --> Direction
HazardData --> HazardType
```