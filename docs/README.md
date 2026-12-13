# Scriptformer

Jeu de plateforme 2D en C# avec MonoGame, fait pour l'UE **Technologies XML** (L3 MIAGE, Université Grenoble Alpes).

On ne dirige pas le personnage au clavier. On écrit à l'avance la liste de ses actions dans un fichier **XML**, puis on lance le script et on regarde si le personnage arrive à la sortie sans mourir.

**Équipe :** Wilkens Colin, Yahia Missouni, Dariya Baissaldina

**Dépôt GitLab :** https://gricad-gitlab.univ-grenoble-alpes.fr/missouny/scriptformer

Le dépôt contient deux dossiers : `Scriptformer` (le code, les données et les outils) et `docs` (toute la documentation, dont ce fichier). Le fichier `LISEZ-MOI_EN_PREMIER.md` à la racine du dépôt indique où se trouve chaque rendu demandé et renvoie ici.

## Prérequis

- Le **SDK .NET 10** (`dotnet --version` doit afficher 10.x).
- **Windows, Linux ou macOS** (voir « Compatibilité » plus bas).
- Une carte graphique avec **OpenGL** (version `DesktopGL`) ou **Vulkan** (version `DesktopVK`), avec des pilotes à jour.
- Internet au premier lancement (téléchargement des paquets MonoGame).
- Un chemin **sans accent** pour le dossier du projet : le Content Builder de MonoGame ne trouve pas les images sinon.

## Lancer le jeu

Toutes les commandes se lancent depuis le dossier `Scriptformer` (celui qui contient `Scriptformer.sln`). Les chemins de ce fichier (`Data/...`, `Source/...`, `Tools/...`) partent aussi de ce dossier.

```
dotnet build
dotnet run --project Platforms/DesktopGL -- Yahia
```

`Yahia` est le nom du joueur (lettres, chiffres, `-` et `_`, 20 au maximum). Sans nom, le joueur s'appelle `Joueur`.

Le jeu existe en deux versions, avec exactement le même code :

| Version | Commande | Graphismes | Systèmes |
|---|---|---|---|
| `DesktopGL` (conseillée) | `dotnet run --project Platforms/DesktopGL` | OpenGL | Windows, Linux, macOS |
| `DesktopVK` | `dotnet run --project Platforms/DesktopVK` | Vulkan | Windows, Linux (avec des pilotes Vulkan) |

## Compatibilité (Windows, Linux, macOS)

Au début, le jeu ne marchait que sous Windows, pour deux raisons :

1. les polices demandaient **Arial**, une police de Windows : sous Linux et macOS, la compilation des polices échouait ;
2. le jeu n'existait qu'en version **Vulkan** (`DesktopVK`) : macOS n'a pas Vulkan, et beaucoup de machines Linux non plus.

Ce que nous avons changé :

- la police **Roboto** (licence Apache 2.0, voir `Content/Assets/Roboto-LICENSE.txt`) est fournie dans `Content/Assets`, à côté des fichiers `.spritefont` : elle ne dépend plus du système ;
- une version **OpenGL** (`Platforms/DesktopGL`) a été ajoutée, comme le conseille le sujet du projet. Elle utilise le même code, les mêmes images et le même `Program.cs` que la version Vulkan ;
- un fichier `.gitlab-ci.yml` (à la racine du dépôt) fait compiler le projet et lancer les tests **sous Linux** à chaque push sur GitLab, pour voir tout de suite si le projet redevient dépendant de Windows.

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

Remarque : depuis Rider (configuration `DesktopGL` ou `DesktopVK`), le jeu lit la copie de `example.xml` qui se trouve dans `Platforms/<version>/bin/Debug/net10.0/Data/Scripts/` (et sauvegarde les profils dans ce dossier `bin`).

## Profils et sauvegarde

- Au lancement, le jeu charge le profil du joueur (`Data/Saves/Players/<nom>.xml`) ou en crée un nouveau.
- À la fin d'une partie (sortie atteinte), la partie est ajoutée au profil et le profil est enregistré.
- Si on ferme le jeu au milieu d'une partie déjà commencée, elle est enregistrée comme **abandonnée**.
- Le joueur est ajouté dans `Data/Saves/players.xml`, donc l'outil de rapports XSLT le prend en compte.
- L'écriture et la lecture se font avec la **sérialisation C#** (`XmlSerializer`), voir `Source/Saving`.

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
| Tests console | `dotnet run --project Tools/ConsoleTests` | fait jouer le jeu, le moteur de script et la sauvegarde sans MonoGame et affiche OK / ERREUR pour chacun des 35 tests |
| Validation XML | `dotnet run --project Tools/XmlValidator` | vérifie que tous les fichiers XML de `Data` respectent leur schéma XSD |
| Rapports XSLT | `dotnet run --project Tools/ReportBuilder` | crée `Data/Saves/games.xml`, la page des meilleurs scores et une page HTML par joueur de `players.xml` (dossier `Reports/`) |

## Organisation des dossiers

| Dossier | Contenu |
|---|---|
| `Source/Game1.cs` | la fenêtre MonoGame : dessin du niveau, panneau, boutons |
| `Source/UI` | la classe `Button` |
| `Source/GameController.cs` | le lien entre l'interface et le jeu (Run, Stop, Reset, messages, sauvegarde) |
| `Source/Gameplay` | les règles du jeu : grille, personnage, créature, pièges, générateur, sortie, partie |
| `Source/Scripting` | le moteur de script : lecture (XSD + DOM/XPath), commandes, exécution |
| `Source/Loaders`, `Source/Models` | lecture du niveau avec `XmlReader` et classes de données |
| `Source/Saving` | les profils des joueurs et leur sérialisation (`XmlSerializer`) |
| `Source/Reporting` | application des feuilles XSLT |
| `Data/Levels`, `Data/Tiles` | le niveau et le jeu de tuiles (XML) |
| `Data/Schemas` | les schémas XSD |
| `Data/Scripts` | le script joué (`example.xml`) et une solution |
| `Data/Saves` | les profils des joueurs, la liste des joueurs et la liste des parties |
| `Data/Xslt` | les trois feuilles XSLT |
| `Content/Assets` | les images (pixel art 16x16), les deux polices du jeu (`.spritefont`) et la police Roboto (avec sa licence) |
| `Platforms/DesktopGL`, `Platforms/DesktopVK` | les deux projets qui lancent le jeu (OpenGL et Vulkan) |
| `Tools` | les programmes annexes |

## Ce qui marche / ce qui manque

**Fait :** un niveau jouable du début à la fin, les 7 commandes, la vérification du script (XSD), les boutons Run / Stop / Reset, le score et les deux fins, les profils des joueurs et la sauvegarde des parties (sérialisation C#), les outils de test, de validation et de rapports.

**Pas fait :** un seul niveau au lieu de trois, pas d'éditeur de script dans la fenêtre (on modifie un fichier), pas de menu ni d'écran pour choisir son profil (le nom est donné au lancement), pas de reprise d'une partie en cours (`savedGame` est lu mais jamais écrit), pas de sons. Les profils `Willy` et `Yahia` sont des exemples écrits à la main.

## Documentation

Les autres documents de ce dossier `docs` :

| Document | Contenu |
|---|---|
| [Description_et_exigences.pdf](Description_et_exigences.pdf) | la consigne du projet (document du professeur) |
| [Rapport_Scriptformer.docx](Rapport_Scriptformer.docx) | le rapport du projet |
| [Video.mp4](Video.mp4) | la vidéo de présentation du jeu (1 min 48 s) |
| [Fiche_signaletique.pdf](Fiche_signaletique.pdf) | la fiche signalétique du jeu, avec les auteurs |
| [Cahier_des_charges.md](Cahier_des_charges.md) | ce que fait le jeu (cahier des charges mis à jour) |
| [Architecture.md](Architecture.md) | l'architecture du logiciel |
| [Technologies_XML.md](Technologies_XML.md) | où et pourquoi on utilise XML, XSD, XmlReader, DOM/XPath, sérialisation et XSLT |
| [Documentation_technique.md](Documentation_technique.md) | les classes et les méthodes |
| [Diagrammes/Diagramme_de_classes.md](Diagrammes/Diagramme_de_classes.md) | le diagramme de classes (images `Diagramme_classes_1` à `Diagramme_classes_4`) |
| [Diagrammes/Diagramme_de_classes_donnees.md](Diagrammes/Diagramme_de_classes_donnees.md) | le diagramme des classes de données du niveau (image `Diagramme_classes_5_donnees_niveau.png`) |
| [Diagrammes/01_Sequence_Execution_Script.md](Diagrammes/01_Sequence_Execution_Script.md) | séquence : lancer un script |
| [Diagrammes/02_Sequence_Collision_Progression.md](Diagrammes/02_Sequence_Collision_Progression.md) | séquence : collisions et fin d'une tentative |
| [Diagrammes/03_Sequence_Rapports_XSLT.md](Diagrammes/03_Sequence_Rapports_XSLT.md) | séquence : créer les rapports XSLT |
| [Diagrammes/04_Diagramme_Fonctionnel.md](Diagrammes/04_Diagramme_Fonctionnel.md) | diagramme fonctionnel : le déroulement d'une partie |
| [Diagrammes/05_Sequence_Sauvegarde_Profil.md](Diagrammes/05_Sequence_Sauvegarde_Profil.md) | séquence : charger et enregistrer le profil |
