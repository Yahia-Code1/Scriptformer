# Scriptformer

Jeu de plateforme 2D en C# avec MonoGame, fait pour l'UE **Technologies XML** (L3 MIAGE, Université Grenoble Alpes).

On ne dirige pas le personnage au clavier. On écrit à l'avance la liste de ses actions dans un fichier **XML**, puis on lance le script et on regarde si le personnage arrive à la sortie sans mourir.

**Équipe :** Wilkens Colin, Yahia Missouni, Doria

## Prérequis

- Le **SDK .NET 10** (`dotnet --version` doit afficher 10.x).
- Une carte graphique compatible **Vulkan** avec des pilotes à jour.
- **Windows** : les polices du jeu utilisent Arial, une police de Windows.
- Internet au premier lancement (téléchargement des paquets MonoGame).
- Un chemin **sans accent** pour le dossier du projet : le Content Builder de MonoGame ne trouve pas les images sinon.

## Lancer le jeu

Toutes les commandes se lancent depuis le dossier `Scriptformer` (celui qui contient `Scriptformer.sln`) :

```
dotnet build
dotnet run --project Platforms/DesktopVK
```

## Jouer

1. Ouvrir `Data/Scripts/example.xml` dans un éditeur de texte et écrire le script.
2. Enregistrer le fichier, puis cliquer sur **Run** dans le jeu.
3. Regarder le personnage. Le panneau de droite affiche le score, l'état du script, la commande en cours et un message.
4. Corriger le script et relancer avec **Run** (le niveau repart toujours du début).

| Bouton | Touche | Action |
|---|---|---|
| Run | Entrée | relit `example.xml` et lance le script depuis le début |
| Stop | S | arrête le script, le niveau reste figé |
| Reset | R | remet le niveau à zéro (après la fin de partie : nouvelle partie) |
| | Échap | quitte le jeu |

Une solution du niveau est donnée dans `Data/Scripts/solution.xml` (copier son contenu dans `example.xml`).

Remarque : depuis Rider, le jeu lit la copie de `example.xml` qui se trouve dans `Platforms/DesktopVK/bin/Debug/net10.0/Data/Scripts/`.

## Écrire un script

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
| `<right distance="n"/>` / `<left distance="n"/>` | marcher de n cases (4 cases par seconde), s'arrête contre un mur |
| `<jump/>` | sauter ; la commande suivante démarre tout de suite, donc on peut sauter en avançant |
| `<crouch/>` / `<stand/>` | se baisser / se relever |
| `<wait frames="n"/>` | attendre n images (60 images = 1 seconde) |
| `<interact/>` | détruire le générateur s'il est tout proche : les pièges électriques s'éteignent |

Le namespace `xmlns="http://www.example.org/script"` est obligatoire. Un script incorrect est refusé et l'erreur s'affiche avec son numéro de ligne.

**Score :** 100 points pour atteindre la sortie, 50 de plus si le générateur est détruit. Générateur détruit = bonne fin, sinon mauvaise fin.

## Les outils (sans graphiques)

| Outil | Commande | Rôle |
|---|---|---|
| Tests console | `dotnet run --project Tools/ConsoleTests` | fait jouer le jeu et le moteur de script sans MonoGame et affiche OK / ERREUR pour chaque test |
| Validation XML | `dotnet run --project Tools/XmlValidator` | vérifie que tous les fichiers XML de `Data` respectent leur schéma XSD |
| Rapports XSLT | `dotnet run --project Tools/ReportBuilder` | crée `Data/Saves/games.xml` et les pages HTML du dossier `Reports/` |

## Organisation des dossiers

| Dossier | Contenu |
|---|---|
| `Source/Game1.cs` | la fenêtre MonoGame : dessin du niveau, panneau, boutons |
| `Source/UI` | la classe `Button` |
| `Source/GameController.cs` | le lien entre l'interface et le jeu (Run, Stop, Reset, messages) |
| `Source/Gameplay` | les règles du jeu : grille, personnage, créature, pièges, générateur, sortie, partie |
| `Source/Scripting` | le moteur de script : lecture (XSD + DOM/XPath), commandes, exécution |
| `Source/Loaders`, `Source/Models` | lecture du niveau avec `XmlReader` et classes de données |
| `Source/Reporting` | application des feuilles XSLT |
| `Data/Levels`, `Data/Tiles` | le niveau et le jeu de tuiles (XML) |
| `Data/Schemas` | les schémas XSD |
| `Data/Scripts` | le script joué (`example.xml`) et une solution |
| `Data/Saves` | des fichiers joueurs d'exemple et la liste des parties |
| `Data/Xslt` | les trois feuilles XSLT |
| `Content/Assets` | les images (pixel art 16x16) et les polices |
| `Tools` | les programmes annexes |

## Ce qui marche / ce qui manque

**Fait :** un niveau jouable du début à la fin, les 7 commandes, la vérification du script (XSD), les boutons Run / Stop / Reset, le score et les deux fins, les outils de test, de validation et de rapports.

**Pas fait :** un seul niveau au lieu de trois, pas d'éditeur de script dans la fenêtre (on modifie un fichier), pas de menu ni d'écran de profil, pas de sauvegarde automatique des parties, pas de sérialisation C#. Les fichiers de `Data/Saves` sont des exemples écrits à la main.

## Documentation

Dans le dossier `docs` à la racine du dépôt :

- `Fiche_signalétique.pdf` : la fiche signalétique du jeu (avec les auteurs) ;
- `Scriptformer_Specification_v1.0.md` : ce que fait le jeu (cahier des charges mis à jour) ;
- `Software_Architecture_Overview_v1.0.md` : l'architecture du logiciel ;
- `Technologies_XML.md` : où et pourquoi on utilise XML, XSD, XmlReader, DOM/XPath et XSLT ;
- `01_…`, `02_…`, `03_…` : les diagrammes de séquence ;
- `04_Diagramme_Fonctionnel.md` : le déroulement d'une partie ;
- `ClassDiagram_Gameplay_Scripting.md` (et ses images) : le diagramme de classes ;
- `Documentation_technique.md` : les classes et les méthodes.
