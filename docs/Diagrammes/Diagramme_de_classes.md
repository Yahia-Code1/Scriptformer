# Scriptformer : diagramme de classes

Ce document présente les classes du jeu en quatre vues :

1. **Vue d'ensemble** : les modules et leurs liens (une classe principale par module).
2. **Logique du jeu** : le niveau « vivant » et la partie (`Source/Gameplay`).
3. **Moteur de script** : les commandes, la lecture et l'exécution du script (`Source/Scripting`).
4. **Sauvegarde** : les profils des joueurs et leur sérialisation (`Source/Saving`).

Les modèles de données lus dans les fichiers XML (`LevelData`, `TileSetData`...) sont détaillés dans
[`Diagramme_de_classes_donnees.md`](Diagramme_de_classes_donnees.md).

Les mêmes diagrammes existent en image : `Diagramme_classes_1_vue_ensemble.png`, `Diagramme_classes_2_logique_jeu.png`, `Diagramme_classes_3_moteur_script.png`, `Diagramme_classes_4_sauvegarde.png`.

**Héritage et composition dans le jeu :**

- héritage : les 7 commandes (`MoveCommand`, `JumpCommand`...) héritent de la classe abstraite `ScriptCommand`,
  et `Game1` hérite de `Game` (MonoGame) ;
- composition : `GameWorld` possède la grille, le personnage, les créatures, les pièges, le générateur et la sortie ;
  `GameController` possède la partie et le moteur de script ; `Game1` possède ses trois boutons ;
  `PlayerProfile` possède ses statistiques et sa liste de parties (`GameRecord`).

Les éléments du niveau (`Player`, `Creature`, `Hazard`, `Generator`, `Exit`) n'ont **pas** de classe mère commune :
chacun a sa propre propriété `Bounds` (composition avec la structure `Bounds`) au lieu d'hériter d'un `GameObject`.

## Comment lire les flèches

| Flèche | Nom UML | Sens dans notre jeu |
|---|---|---|
| ◆── (losange plein) | **composition** | la classe *possède* l'autre et la crée : sans `GameWorld`, son `Player` n'existe pas |
| ◇── (losange vide) | **agrégation** | la classe *utilise une liste* d'objets créés ailleurs : le `ScriptRunner` reçoit les commandes du `ScriptParser` |
| ──▷ (triangle vide) | **héritage** | `MoveCommand` *est une* `ScriptCommand` |
| ──> (trait plein) | **association** | la classe garde une référence vers l'autre : un `Hazard` connaît son `Generator` |
| - - -> (pointillés) | **dépendance** | la classe se sert de l'autre ponctuellement (paramètre, valeur renvoyée) |

## 1. Vue d'ensemble

```mermaid
classDiagram
    direction TB

    namespace Interface {
        class Game1
        class Button
    }
    namespace Controleur {
        class GameController
    }
    namespace MoteurDeScript {
        class ScriptParser
        class ScriptRunner
        class ScriptCommand {
            <<abstract>>
        }
    }
    namespace LogiqueDuJeu {
        class GameSession
        class GameWorld
    }
    namespace GestionDesDonnees {
        class LevelLoader
        class LevelData
    }
    namespace Rapports {
        class ReportGenerator {
            <<static>>
        }
    }
    namespace Sauvegarde {
        class SaveManager {
            <<static>>
        }
        class PlayerProfile
    }

    Game1 --> GameController : utilise
    Game1 *-- "3" Button : Run, Stop, Reset
    GameController *-- GameSession
    GameController *-- GameWorld
    GameController *-- ScriptParser
    GameController *-- ScriptRunner
    GameController ..> LevelLoader : charge le niveau
    LevelLoader ..> LevelData : crée
    GameWorld ..> LevelData : construit depuis
    ScriptParser ..> ScriptCommand : crée
    ScriptRunner o-- "*" ScriptCommand : exécute
    ScriptRunner --> GameWorld : fait avancer
    ScriptCommand ..> GameWorld : agit sur
    GameController --> PlayerProfile : profil du joueur
    GameController ..> SaveManager : charge / enregistre
    SaveManager ..> PlayerProfile : XmlSerializer
```

`GameController` est le point d'entrée de l'interface : `Game1` ne parle qu'à lui. Il possède la partie (`GameSession`),
le niveau (`GameWorld`) et le moteur de script (`ScriptParser`, `ScriptRunner`).
`Game1` possède trois `Button` (Run, Stop, Reset) : un rectangle cliquable avec un texte.
Le contrôleur garde aussi le `PlayerProfile` du joueur et passe par `SaveManager` pour le charger et l'enregistrer.

## 2. Logique du jeu

```mermaid
classDiagram
    direction TB

    class GameWorld {
        +TileGrid Grid
        +Player Player
        +Generator Generator
        +Exit Exit
        +List~Creature~ Creatures
        +List~Hazard~ Hazards
        +LevelState State
        +DeathCause DeathCause
        +int Frame
        +GameWorld(LevelData level, TileSetData tileset)
        +MovePlayer(float dx) float
        +PlayerJump() bool
        +PlayerCrouch()
        +PlayerStand() bool
        +PlayerInteract() bool
        +Update()
        +Reset()
    }

    class TileGrid {
        +int Width
        +int Height
        +int TileSize
        +GetCollision(int x, int y) TileCollision
        +IsSolid(int x, int y) bool
        +IsLethal(int x, int y) bool
        +OverlapsSolid(Bounds b) bool
        +OverlapsLethal(Bounds b) bool
    }

    class Player {
        +float X
        +float Y
        +float Height
        +float VelocityY
        +bool IsOnGround
        +bool IsCrouching
        +bool IsDead
        +Bounds Bounds
        +MoveHorizontally(float dx, TileGrid grid) float
        +Jump() bool
        +Crouch()
        +Stand(TileGrid grid) bool
        +UpdatePhysics(TileGrid grid)
        +DetectGround(TileGrid grid)
        +Die()
        +Reset()
    }

    class Creature {
        +string Id
        +float X
        +float MinX
        +float MaxX
        +Direction Direction
        +Bounds Bounds
        +Update()
        +Reset()
    }

    class Hazard {
        +string Id
        +HazardType Type
        +Bounds Bounds
        +bool IsActive
        +Kills(Player player) bool
    }

    class Generator {
        +string Id
        +Bounds Bounds
        +bool IsDestroyed
        +IsInReach(Player player) bool
        +TryDestroy(Player player) bool
        +Reset()
    }

    class Exit {
        +string Id
        +Bounds Bounds
        +IsReachedBy(Player player) bool
    }

    class Bounds {
        <<struct>>
        +float X
        +float Y
        +float Width
        +float Height
        +Intersects(Bounds other) bool
    }

    class GameSession {
        +int CurrentLevelNumber
        +int Score
        +bool IsFinished
        +GameEnding Ending
        +CompleteCurrentLevel(bool generatorDestroyed) int
        +Restore(int level, List~int~ generators)$ GameSession
    }

    class LevelState {
        <<enumeration>>
        Playing
        Dead
        Completed
    }
    class DeathCause {
        <<enumeration>>
        None
        Spikes
        Creature
        ElectricTrap
        Fall
    }
    class GameEnding {
        <<enumeration>>
        None
        Good
        Bad
    }

    GameWorld *-- "1" TileGrid
    GameWorld *-- "1" Player
    GameWorld *-- "0..*" Creature
    GameWorld *-- "0..*" Hazard
    GameWorld *-- "1" Generator
    GameWorld *-- "1" Exit
    Hazard --> "1" Generator : alimenté par
    GameWorld --> LevelState
    GameWorld --> DeathCause
    GameSession --> GameEnding
    Player ..> Bounds
    Player ..> TileGrid : collisions
```

- **Composition** : `GameWorld` crée et possède la grille, le personnage, les créatures, les pièges, le générateur et la sortie.
  Quand on recommence le niveau, c'est lui qui les remet à zéro (`Reset`).
- **Association** : chaque `Hazard` garde une référence vers le `Generator` du niveau. Un piège électronique n'est actif
  (`IsActive`) que tant que le générateur n'est pas détruit.
- **Énumérations** : `LevelState` (où en est la tentative), `DeathCause` (ce qui a tué le personnage) et
  `GameEnding` (la fin obtenue).
- `GameSession.Restore` est **statique** (souligné) : on l'appelle sur la classe pour recréer une partie sauvegardée.
  Elle est prête, mais pas encore utilisée : les parties finies sont sauvegardées, mais on ne reprend pas une partie en cours.

## 3. Moteur de script

```mermaid
classDiagram
    direction TB

    class ScriptCommand {
        <<abstract>>
        +int LineNumber
        +Step(GameWorld world)* CommandStatus
        +Reset()
    }
    class MoveCommand {
        +Direction Direction
        +int Distance
        +Step(GameWorld world) CommandStatus
        +Reset()
    }
    class WaitCommand {
        +int Frames
        +Step(GameWorld world) CommandStatus
        +Reset()
    }
    class JumpCommand {
        +Step(GameWorld world) CommandStatus
    }
    class CrouchCommand {
        +Step(GameWorld world) CommandStatus
    }
    class StandCommand {
        +Step(GameWorld world) CommandStatus
    }
    class InteractCommand {
        +Step(GameWorld world) CommandStatus
    }

    class CommandStatus {
        <<enumeration>>
        Running
        Finished
        FinishedInstantly
    }

    class ScriptParser {
        +ScriptParser(string schemaPath)
        +Parse(string scriptText) ScriptParseResult
    }
    class ScriptParseResult {
        +List~ScriptCommand~ Commands
        +List~ScriptError~ Errors
        +bool IsValid
    }
    class ScriptError {
        <<struct>>
        +int Line
        +string Message
    }

    class ScriptRunner {
        +GameWorld World
        +ScriptRunState State
        +ScriptCommand CurrentCommand
        +bool HasResult
        +Start(List~ScriptCommand~ commands)
        +Stop()
        +Reset()
        +Update()
    }
    class ScriptRunState {
        <<enumeration>>
        Ready
        Running
        Stopped
        LevelCompleted
        PlayerDied
        ScriptEndedWithoutExit
    }

    class GameController {
        +GameSession Session
        +GameWorld World
        +string Message
        +List~ScriptError~ Errors
        +int Attempts
        +int Deaths
        +ScriptRunState State
        +ScriptCommand CurrentCommand
        +PlayerProfile Profile
        +Run(string scriptText)
        +Stop()
        +Reset()
        +Update()
        +SaveAbandonedGame()
        +DeathText(DeathCause cause)$ string
    }

    ScriptCommand <|-- MoveCommand
    ScriptCommand <|-- WaitCommand
    ScriptCommand <|-- JumpCommand
    ScriptCommand <|-- CrouchCommand
    ScriptCommand <|-- StandCommand
    ScriptCommand <|-- InteractCommand
    ScriptCommand ..> CommandStatus

    ScriptParser ..> ScriptParseResult : renvoie
    ScriptParseResult o-- "*" ScriptCommand
    ScriptParseResult o-- "*" ScriptError
    ScriptRunner o-- "*" ScriptCommand
    ScriptRunner --> ScriptRunState

    GameController *-- ScriptParser
    GameController *-- ScriptRunner
```

- **Héritage** : `ScriptCommand` est **abstraite**. Elle déclare `Step(GameWorld)` sans la coder (en italique) ;
  chacune des 7 commandes du jeu la redéfinit à sa façon. Le `ScriptRunner` appelle `Step` sans savoir de quelle
  commande il s'agit : c'est le **polymorphisme**.
- Le même héritage existe dans `Script.xsd` : les types `MoveCommand` et `WaitCommand` étendent le type `Command`
  (`complexContent / extension`).
- `ScriptParser` lit le texte du joueur (XSD, puis DOM + XPath) et renvoie un `ScriptParseResult` :
  soit la liste des commandes, soit la liste des erreurs (`ScriptError`, avec le numéro de ligne).
- `ScriptRunner` exécute les commandes une par une, à chaque frame, et indique le résultat dans `ScriptRunState`.

## 4. Sauvegarde

```mermaid
classDiagram
    direction TB

    class SaveManager {
        <<static>>
        +IsValidName(string name)$ bool
        +LoadOrCreate(string savesDir, string playerName)$ PlayerProfile
        +Save(string savesDir, PlayerProfile profile)$
        +ProfilePath(string savesDir, string playerName)$ string
    }

    class PlayerProfile {
        +string Name
        +DateTime Created
        +PlayerStatistics Statistics
        +List~int~ CompletedLevels
        +List~GameRecord~ Games
        +SavedGame SavedGame
        +string FileName
        +AddGame(GameRecord game)
    }

    class PlayerStatistics {
        +int GamesPlayed
        +int BestScore
        +int TotalScore
        +int TotalAttempts
        +int TotalDeaths
    }

    class GameRecord {
        +DateTime Date
        +int Score
        +GameResult Result
        +GameEnding Ending
        +bool GeneratorDestroyed
        +int Attempts
        +int Deaths
    }

    class SavedGame {
        +DateTime Started
        +int Level
        +int Attempts
        +string Script
    }

    class PlayerList {
        +List~PlayerEntry~ Players
    }

    class PlayerEntry {
        +string Name
        +string File
    }

    class GameResult {
        <<enumeration>>
        Completed
        Abandoned
    }

    class GameEnding {
        <<enumeration>>
        None
        Good
        Bad
    }

    PlayerProfile *-- "1" PlayerStatistics
    PlayerProfile *-- "0..*" GameRecord
    PlayerProfile *-- "0..1" SavedGame
    PlayerList *-- "0..*" PlayerEntry
    GameRecord --> GameResult
    GameRecord --> GameEnding
    SaveManager ..> PlayerProfile : lit / écrit
    SaveManager ..> PlayerList : lit / écrit
```

- **Sérialisation** : `SaveManager` transforme un `PlayerProfile` en fichier XML (`Serialize`) et un fichier en `PlayerProfile` (`Deserialize`) avec `XmlSerializer`.
  Les attributs C# (`[XmlRoot]`, `[XmlAttribute]`, `[XmlArray]`, `[XmlEnum]`) donnent le format exact de `Player.xsd`.
- **Composition** : un profil possède ses statistiques, sa liste de parties et, parfois, une partie en cours.
- **Énumérations** : `GameResult` (partie finie ou abandonnée) et `GameEnding` (la fin, reprise de la logique du jeu).
- **Lecture seule** : `CompletedLevels`, `Games` et `Players` sont des listes sans `set` ; `FileName` est calculée et n'est pas sauvegardée.
