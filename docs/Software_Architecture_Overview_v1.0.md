# Scriptformer — Architecture du logiciel

**Version :** 1.1 (mise à jour pour décrire le code actuel)

Le jeu est découpé en cinq parties. Chaque partie a son dossier dans `Scriptformer/Source`.

## 1. Interface (MonoGame)

Dossiers : `Source/Game1.cs`, `Source/UI/Button.cs`

- Ouvre la fenêtre : le niveau à gauche, le panneau à droite.
- Dessine le niveau avec les images de `Content/Assets`.
- Gère les boutons Run, Stop, Reset (souris) et les touches Entrée, S, R.
- Lit le fichier `Data/Scripts/example.xml` quand on clique sur Run.
- Affiche le message, le score et un grand titre (WASTED, BONNE FIN...).
- Ne parle qu'au `GameController`.

## 2. Contrôleur

Fichier : `Source/GameController.cs`

- Fait le lien entre l'interface, le moteur de script et la logique du jeu.
- `Run(texte)` : vérifie le script et le lance. `Stop()`, `Reset()` : les deux autres boutons.
- `Update()` : appelé à chaque image, fait avancer le script.
- Prépare le texte du message pour le joueur et compte les tentatives et les morts.

## 3. Moteur de script

Dossier : `Source/Scripting`

- `ScriptParser` : vérifie le script avec `Script.xsd` (XmlReader), puis lit les commandes avec DOM + XPath.
- Une classe par commande (`MoveCommand`, `JumpCommand`, `WaitCommand`...), toutes filles de `ScriptCommand`.
- `ScriptRunner` : exécute les commandes une par une, image par image, et donne le résultat (mort, sortie, script fini...).

## 4. Logique du jeu

Dossier : `Source/Gameplay`

- `GameWorld` : le niveau « vivant ». Il contient la grille, le personnage, la créature, les pièges, le générateur et la sortie.
- `Player` : marche, saut, gravité, collisions.
- `Creature`, `Hazard`, `Generator`, `Exit`, `TileGrid` : les éléments du niveau.
- `GameSession` : le score et la fin obtenue.

## 5. Données et rapports

Dossiers : `Source/Loaders`, `Source/Models`, `Source/Reporting`, `Data`

- `LevelLoader` : lit le niveau et le jeu de tuiles avec `XmlReader`, après validation XSD, et remplit les classes de `Source/Models`.
- `ReportGenerator` : applique une feuille XSLT (utilisé par l'outil `ReportBuilder`).
- `Data` : tous les fichiers XML, XSD et XSLT.

## Schéma

```mermaid
flowchart TD
    J["Joueur"]
    F["Fichier example.xml"]
    UI["Interface<br/>Game1 + Button"]
    GC["Contrôleur<br/>GameController"]
    SE["Moteur de script<br/>ScriptParser + ScriptRunner"]
    GL["Logique du jeu<br/>GameWorld, Player, GameSession"]
    LL["Chargement du niveau<br/>LevelLoader"]
    XML["Data : niveau, tuiles, schémas XSD"]

    J -->|"écrit le script"| F
    J -->|"clique Run / Stop / Reset"| UI
    UI -->|"lit"| F
    UI -->|"Run(texte), Stop, Reset, Update"| GC
    GC --> SE
    SE -->|"commandes"| GL
    GC -->|"au démarrage"| LL
    LL -->|"lit et valide"| XML
    LL -->|"LevelData"| GL
    GL -->|"état du niveau"| UI
    GC -->|"message, score"| UI
```

## Les programmes annexes

Ils sont dans `Tools` et n'utilisent pas MonoGame.

```mermaid
flowchart LR
    CT["ConsoleTests"] -->|"joue le niveau sans graphiques"| GC2["GameController, GameWorld, ScriptParser"]
    XV["XmlValidator"] -->|"vérifie chaque fichier avec son XSD"| D["Data/*.xml"]
    RB["ReportBuilder"] -->|"XSLT"| R["games.xml + pages HTML"]
```

| Programme | Rôle |
|---|---|
| `ConsoleTests` | 25 tests du jeu et du moteur de script, avec affichage OK / ERREUR |
| `XmlValidator` | trouve le bon schéma grâce au namespace de chaque fichier et le valide |
| `ReportBuilder` | `players.xml` → `games.xml` → page des meilleurs scores, et une page par joueur |

## Ce qui n'existe pas encore

La partie « gestion des données » prévue au départ n'est pas faite : pas de profils, pas de sauvegarde ni de chargement de partie, pas d'historique écrit par le jeu, pas de sérialisation C#. La méthode `GameSession.Restore` existe mais n'est appelée nulle part.
