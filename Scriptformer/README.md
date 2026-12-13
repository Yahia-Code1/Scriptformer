# Scriptformer

Jeu de plateforme 2D en C# et MonoGame, réalisé dans le cadre de l'UE **Technologies XML** (L3 MIAGE, Université Grenoble Alpes).

Le joueur ne contrôle pas le personnage au clavier : il écrit à l'avance, en **XML**, la liste des actions du personnage, puis lance son script et regarde si le personnage atteint la sortie sans toucher les pics, la créature ou le piège électrique.

**Équipe :** Wilkens Colin, Yahia Missouni, Doria

## Prérequis

- Le **SDK .NET 10** (`dotnet --version` doit afficher 10.x).
- Une carte graphique compatible **Vulkan**, avec des pilotes à jour (version DesktopVK).
- Une connexion internet au premier lancement : les paquets MonoGame sont téléchargés automatiquement.
- ⚠️ Un chemin **sans accent** pour le dossier du projet (par exemple `C:\Projets\scriptformer`) : le Content Builder de MonoGame ne trouve pas les images si le chemin contient un accent.

## Lancer le jeu

Toutes les commandes se lancent depuis le dossier `Scriptformer` (celui qui contient `Scriptformer.sln`) :

```
dotnet build
dotnet run --project Platforms/DesktopVK
```

Le personnage joue le script `Data/Scripts/example.xml`. On peut modifier ce fichier pendant que le jeu tourne, puis appuyer sur **Entrée** pour relancer le script. **S** arrête le script, **R** remet le niveau à zéro, **Échap** quitte. Le message (erreur, mort, réussite) et le score s'affichent dans le titre de la fenêtre. Une solution du niveau 1 est donnée dans `Data/Scripts/solution.xml`.

## Les outils

| Outil | Commande | Rôle |
|---|---|---|
| Tests console | `dotnet run --project Tools/ConsoleTests` | Fait jouer le cœur du jeu et le moteur de script **sans graphiques** et affiche OK / ERREUR pour chaque test |
| Validation XML | `dotnet run --project Tools/XmlValidator` | Vérifie que tous les fichiers XML de `Data` respectent leur schéma XSD |
| Rapports XSLT | `dotnet run --project Tools/ReportBuilder` | Produit `Data/Saves/games.xml` et les pages HTML du dossier `Reports/` (joueurs, meilleurs scores) |

## Écrire un script

Un script commence par la balise `<script>` avec son namespace, puis contient les commandes dans l'ordre :

```xml
<script xmlns="http://www.example.org/script">
    <right distance="3"/>
    <jump/>
    <right distance="2"/>
    <wait frames="30"/>
    <interact/>
</script>
```

| Commande | Effet |
|---|---|
| `<right distance="n"/>` / `<left distance="n"/>` | marcher de n cases (4 cases par seconde) ; s'arrête contre un mur |
| `<jump/>` | sauter ; la commande suivante démarre tout de suite, ce qui permet de sauter en avançant |
| `<crouch/>` / `<stand/>` | se baisser / se relever |
| `<wait frames="n"/>` | attendre n images (60 images = 1 seconde) |
| `<interact/>` | détruire le générateur s'il est tout proche : les pièges électriques s'éteignent |

Score : 100 points pour atteindre la sortie, 50 de plus si le générateur a été détruit. Détruire le générateur donne la bonne fin.

## Organisation des dossiers

| Dossier | Contenu |
|---|---|
| `Source/Gameplay` | Logique du jeu : grille, personnage, créature, pièges, générateur, sortie, monde, partie |
| `Source/Scripting` | Moteur de script : lecture (XSD + DOM/XPath), commandes, exécution |
| `Source/Loaders`, `Source/Models` | Lecture des niveaux avec `XmlReader` et modèles de données |
| `Source/Reporting` | Application des feuilles XSLT |
| `Source/GameController.cs` | Le lien entre l'interface et le jeu (Run, Stop, Reset) |
| `Source/Game1.cs` | Fenêtre MonoGame et affichage |
| `Data/Levels`, `Data/Tiles` | Le niveau et le jeu de tuiles (XML) |
| `Data/Schemas` | Les schémas XSD de tous les fichiers XML |
| `Data/Scripts` | Exemples de scripts |
| `Data/Saves` | Fichiers des joueurs et liste des parties |
| `Data/Xslt` | Les trois feuilles XSLT |
| `Tools` | Les programmes annexes (tests console, validation, rapports) |
| `Content`, `Resources`, `Platforms` | Images, icônes et projets MonoGame |

## Documentation

Dans le dossier `docs` à la racine du dépôt :

- `Scriptformer_Specification_v1.0.md` : le cahier des charges ;
- `Software_Architecture_Overview_v1.0.md` : l'architecture du logiciel ;
- `01_…`, `02_…`, `03_…` : les diagrammes de séquence ;
- `ClassDiagram_Gameplay_Scripting.md` (et ses images) : le diagramme de classes ;
- `Documentation_technique.md` : la description des classes et des méthodes.
