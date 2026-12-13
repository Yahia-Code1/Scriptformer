# Scriptformer : architecture du logiciel

**Version :** 1.2 (mise à jour pour décrire le code actuel)

Le jeu est découpé en six parties. Chaque partie a son dossier dans `Scriptformer/Source`.

## 1. Interface (MonoGame)

Dossiers : `Source/Game1.cs`, `Source/UI/Button.cs`, `Platforms/DesktopVK/Program.cs`, `Platforms/DesktopGL`

- Deux projets lancent le jeu : `DesktopGL` (OpenGL, Windows / Linux / macOS) et `DesktopVK` (Vulkan). Ils compilent le même code (`Source`), les mêmes images (`Content`) et le même `Program.cs` ; seule la bibliothèque graphique de MonoGame change.
- `Program.cs` lit le nom du joueur sur la ligne de commande et lance `Game1`.
- Ouvre la fenêtre : le niveau à gauche, le panneau à droite.
- Dessine le niveau avec les images de `Content/Assets`.
- Gère les boutons Run, Stop, Reset (souris) et les touches Entrée, S, R.
- Lit le fichier `Data/Scripts/example.xml` quand on clique sur Run.
- Affiche le message, le score, le joueur et son record, et un grand titre (WASTED, BONNE FIN...).
- Quand la fenêtre se ferme, demande d'enregistrer la partie abandonnée.
- Ne parle qu'au `GameController`.

## 2. Contrôleur

Fichier : `Source/GameController.cs`

- Fait le lien entre l'interface, le moteur de script, la logique du jeu et la sauvegarde.
- `Run(texte)` : vérifie le script et le lance. `Stop()`, `Reset()` : les deux autres boutons.
- `Update()` : appelé à chaque image, fait avancer le script.
- Prépare le texte du message pour le joueur et compte les tentatives et les morts.
- Charge le profil du joueur au démarrage et l'enregistre à la fin de chaque partie.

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

## 5. Chargement du niveau et rapports

Dossiers : `Source/Loaders`, `Source/Models`, `Source/Reporting`, `Data`

- `LevelLoader` : lit le niveau et le jeu de tuiles avec `XmlReader`, après validation XSD, et remplit les classes de `Source/Models`.
- `ReportGenerator` : applique une feuille XSLT (utilisé par l'outil `ReportBuilder`).
- `Data` : tous les fichiers XML, XSD et XSLT.

## 6. Sauvegarde des profils

Dossier : `Source/Saving`

- `PlayerProfile` : le profil d'un joueur (statistiques, niveaux terminés, liste des parties).
- `SaveManager` : charge et enregistre les profils avec `XmlSerializer`, et tient à jour `Data/Saves/players.xml`.
- Les fichiers écrits respectent `Player.xsd` et `Players.xsd`, donc le programme de validation et les feuilles XSLT marchent dessus.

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
    SV["Sauvegarde<br/>SaveManager + PlayerProfile"]
    XML["Data : niveau, tuiles, schémas XSD"]
    SAV["Data/Saves : profils, players.xml"]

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
    GC -->|"charge / enregistre le profil"| SV
    SV -->|"XmlSerializer"| SAV
```

## Les programmes annexes

Ils sont dans `Tools` et n'utilisent pas MonoGame.

```mermaid
flowchart LR
    CT["ConsoleTests"] -->|"joue le niveau et teste la sauvegarde"| GC2["GameController, GameWorld, ScriptParser, SaveManager"]
    XV["XmlValidator"] -->|"vérifie chaque fichier avec son XSD"| D["Data/*.xml"]
    RB["ReportBuilder"] -->|"XSLT"| R["games.xml + pages HTML"]
```

| Programme | Rôle |
|---|---|
| `ConsoleTests` | 35 tests du jeu, du moteur de script et de la sauvegarde, avec affichage OK / ERREUR |
| `XmlValidator` | trouve le bon schéma grâce au namespace de chaque fichier et le valide |
| `ReportBuilder` | `players.xml` donne `games.xml`, puis la page des meilleurs scores, et une page par joueur (liste lue avec DOM + XPath) |

## Compatibilité et vérification automatique

- Les polices sont faites avec la police Roboto, fournie dans `Content/Assets` : la compilation ne dépend plus des polices installées sur l'ordinateur.
- Le fichier `.gitlab-ci.yml` (racine du dépôt) compile le projet et lance `ConsoleTests`, `XmlValidator` et `ReportBuilder` sous Linux à chaque push sur GitLab.

## Ce qui n'existe pas encore

- Pas de menu ni d'écran pour choisir son profil : le nom est donné au lancement.
- Pas de reprise d'une partie en cours : l'élément `savedGame` des profils est lu, mais le jeu ne l'écrit pas, et la méthode `GameSession.Restore` n'est appelée nulle part.
- Un seul niveau.
- Pas de sons.
