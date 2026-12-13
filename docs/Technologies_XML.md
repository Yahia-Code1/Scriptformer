# Scriptformer : où et pourquoi nous utilisons les technologies XML

Ce document répond à la consigne : expliquer où et dans quel but chaque technologie demandée est utilisée.
Les chemins sont donnés depuis le dossier `Scriptformer`.

## 1. Fichiers XML

| Fichier | Rôle |
|---|---|
| `Data/Levels/Level_01.xml` | **initialisation du jeu** : la carte du niveau (couches de tuiles), le départ du personnage, la créature, le piège, le générateur et la sortie. Il est lu au démarrage du jeu. |
| `Data/Tiles/tileset.xml` | le jeu de tuiles : pour chaque numéro de tuile, son nom et sa collision (vide, solide, mortelle). |
| `Data/Scripts/example.xml` | le script écrit par le joueur ; le jeu le relit à chaque clic sur Run. |
| `Data/Scripts/solution.xml` | une solution du niveau (bonne fin). |
| `Data/Saves/Players/*.xml` | **profil d'un joueur** et **sauvegarde de ses parties** : statistiques, niveaux terminés, liste des parties (finies ou abandonnées). Écrits par le jeu à la fin de chaque partie. `Willy.xml` et `Yahia.xml` sont des exemples écrits à la main (avec en plus une partie en cours, `savedGame`). |
| `Data/Saves/players.xml` | la liste des joueurs et le chemin de leur fichier ; le jeu y ajoute chaque nouveau joueur. |
| `Data/Saves/games.xml` | la liste de toutes les parties (joueur, date, score). Ce fichier est **produit** par une feuille XSLT. |

## 2. Schémas XSD

Il y a un schéma par type de fichier, dans `Data/Schemas`. Chaque schéma a son propre namespace.

| Schéma | Ce qu'il vérifie (exemples) |
|---|---|
| `Level.xsd` | tailles positives, coordonnées non négatives, direction `left` / `right`, type de piège. Les types d'objets s'étendent les uns les autres (`extension`) : une position, puis une position avec un id, puis un objet avec une taille, puis une créature. |
| `tileset.xsd` | id et nom de chaque tuile, collision `none` / `solid` / `lethal`. |
| `Script.xsd` | les 7 commandes autorisées, `distance` entre 1 et 100, `frames` entre 1 et 3600. `MoveCommand` et `WaitCommand` étendent le type `Command`. |
| `Player.xsd` | nom du joueur (lettres, chiffres, `-`, `_`), dates, score entre 0 et 150, résultat et fin en énumérations. Les profils écrits par le jeu respectent ce schéma (c'est vérifié par un test). |
| `Players.xsd` | la liste des joueurs. |
| `Games.xsd` | la liste des parties. |

Pourquoi : refuser un fichier faux **avant** de s'en servir, et donner une erreur claire (avec la ligne) au lieu d'un plantage.

## 3. Programme de validation

`Tools/XmlValidator` (commande `dotnet run --project Tools/XmlValidator`) :

1. il charge et vérifie tous les schémas de `Data/Schemas` ;
2. pour chaque fichier XML de `Data`, il lit le namespace de la racine, choisit le schéma qui a ce namespace et valide le fichier ;
3. il affiche OK ou les erreurs (ligne, colonne), et un bilan.

Pourquoi : vérifier d'un coup que tous les fichiers du jeu sont bien formés et valides.

## 4. XmlReader

| Où | Pourquoi |
|---|---|
| `Source/Loaders/LevelLoader.cs` | lire le niveau et le jeu de tuiles. Le fichier est d'abord lu une fois avec validation XSD, puis lu élément par élément pour remplir les classes de `Source/Models`. Le `XmlReader` lit le fichier du début à la fin sans tout garder en mémoire. |
| `Source/Scripting/ScriptParser.cs` | première passe sur le script du joueur : validation avec `Script.xsd` et récupération du **numéro de ligne** de chaque commande (pour les messages d'erreur et le panneau). |
| `Tools/XmlValidator` | valider chaque fichier avec son schéma. |
| `Source/Saving/SaveManager.cs` | ouvrir le fichier d'un profil (DTD interdite) et le donner à `XmlSerializer` pour la désérialisation. |

## 5. DOM + XPath

| Où | Pourquoi |
|---|---|
| `Source/Scripting/ScriptParser.cs` | deuxième passe sur le script : le texte est chargé dans un `XmlDocument` (DOM), puis la requête XPath `/sc:script/*` (avec un `XmlNamespaceManager`) donne toutes les commandes dans l'ordre. Les attributs `distance` et `frames` sont lus avec `GetAttribute`. Chaque balise devient un objet commande (`MoveCommand`, `JumpCommand`...). |
| `Tools/ReportBuilder/Program.cs` | `players.xml` est chargé dans un `XmlDocument`, puis la requête XPath `/ps:players/ps:player` donne chaque joueur : on crée une page HTML pour chacun. |

## 6. XSLT

Les feuilles sont dans `Data/Xslt`. Elles sont appliquées par `Source/Reporting/ReportGenerator.cs` (`XslCompiledTransform`), appelé par l'outil `Tools/ReportBuilder`.

| Feuille | Entrée | Sortie | Rôle |
|---|---|---|---|
| `PlayerPage.xsl` | `Players/<nom>.xml` (un joueur) | `Reports/Player_<nom>.html` | page HTML d'un joueur et de ses parties (une page par joueur de `players.xml`) |
| `GamesIndex.xsl` | `players.xml` | `Data/Saves/games.xml` | fichier XML de toutes les parties (nom, date, score). La fonction `document()` ouvre le fichier de chaque joueur. |
| `HighScores.xsl` | `games.xml` | `Reports/HighScores.html` | page HTML des meilleurs scores, triés du plus grand au plus petit (`xsl:sort`) |

## 7. Sérialisation C# (XmlSerializer)

| Où | Pourquoi |
|---|---|
| `Source/Saving/PlayerProfile.cs` | les classes sérialisées : `PlayerProfile`, `PlayerStatistics`, `GameRecord`, `SavedGame`, `PlayerList`, `PlayerEntry`. Des attributs `[XmlRoot]`, `[XmlAttribute]`, `[XmlArray]`, `[XmlEnum]`... indiquent comment écrire chaque donnée pour que le fichier respecte `Player.xsd`. |
| `Source/Saving/SaveManager.cs` | `LoadOrCreate` : du fichier vers l'objet (`Deserialize`) ; `Save` : de l'objet vers le fichier (`Serialize`), puis mise à jour de `players.xml`. |
| `Source/GameController.cs` | charge le profil au démarrage ; à la fin d'une partie (ou quand on quitte au milieu), ajoute la partie et enregistre le profil. |

Ce que contiennent les objets sérialisés (consigne du cours) :

- **des listes** : `CompletedLevels` (liste d'entiers), `Games` (liste de `GameRecord`), `PlayerList.Players` ;
- **des énumérations** : `GameResult` (`completed`, `abandoned`) et `GameEnding` (`none`, `good`, `bad`), le type de fin du jeu lui-même ;
- **des données en lecture seule** : les listes sont des propriétés sans `set` (on ne peut que les remplir, `XmlSerializer` les remplit aussi en lisant), et `FileName` est calculée à partir du nom, donc elle n'est pas sauvegardée (`[XmlIgnore]`) ;
- **des données en lecture-écriture** : le nom, la date de création, les statistiques, les attributs de chaque partie.

Pourquoi : garder les résultats de chaque joueur entre deux lancements du jeu, et nourrir les rapports XSLT avec de vraies parties.
