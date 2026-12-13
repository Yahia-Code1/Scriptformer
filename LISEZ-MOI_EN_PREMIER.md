# Scriptformer : à lire en premier

Jeu de plateforme 2D en C# avec MonoGame, fait pour l'UE **Technologies XML** (L3 MIAGE, Université Grenoble Alpes).
On ne dirige pas le personnage au clavier : on écrit ses actions dans un script **XML**, puis on regarde s'il atteint la sortie.

**Équipe :** Wilkens Colin, Yahia Missouni, Dariya Baissaldina

**Dépôt GitLab :** https://gricad-gitlab.univ-grenoble-alpes.fr/missouny/scriptformer

```
git clone https://gricad-gitlab.univ-grenoble-alpes.fr/missouny/scriptformer.git
```

## Où trouver chaque rendu demandé

| Rendu demandé | Où le trouver |
|---|---|
| Fiche signalétique en PDF, avec les auteurs | [docs/Fiche_signaletique.pdf](docs/Fiche_signaletique.pdf) |
| Document : où et pourquoi chaque technologie est utilisée | [docs/Technologies_XML.md](docs/Technologies_XML.md) (résumé aussi dans la partie 6 du rapport) |
| Projet C# : code source | [Scriptformer/Source](Scriptformer/Source) (le jeu) et [Scriptformer/Tools](Scriptformer/Tools) (tests, validation XML, rapports XSLT) |
| Projet C# : documentation technique (classes et méthodes) | [docs/Documentation_technique.md](docs/Documentation_technique.md) |
| Projet C# : ressources graphiques et polices | [Scriptformer/Content/Assets](Scriptformer/Content/Assets) : images en pixel art (`.png`) et police Roboto (`.ttf`, avec sa licence) |
| Projet C# : ressources textuelles | [Scriptformer/Data](Scriptformer/Data) : niveau, tuiles, scripts, sauvegardes (XML), schémas (XSD) et feuilles XSLT |
| Projet C# : ressources sonores | pas de sons dans le jeu (non réalisé) |
| Diagrammes UML de classes | [docs/Diagrammes/Diagramme_de_classes.md](docs/Diagrammes/Diagramme_de_classes.md) et [docs/Diagrammes/Diagramme_de_classes_donnees.md](docs/Diagrammes/Diagramme_de_classes_donnees.md) (aussi en images : `docs/Diagrammes/Diagramme_classes_1` à `5`) |
| Diagrammes UML de séquence | [docs/Diagrammes/01_Sequence_Execution_Script.md](docs/Diagrammes/01_Sequence_Execution_Script.md), [02](docs/Diagrammes/02_Sequence_Collision_Progression.md), [03](docs/Diagrammes/03_Sequence_Rapports_XSLT.md) et [05](docs/Diagrammes/05_Sequence_Sauvegarde_Profil.md) (le 04 est le [diagramme fonctionnel](docs/Diagrammes/04_Diagramme_Fonctionnel.md)) |
| Vidéo de présentation (moins de 2 minutes) | [docs/Video.mp4](docs/Video.mp4) (1 min 48 s) |
| Lien vers le dépôt | le dépôt GitLab de l'université, voir le lien en haut de ce fichier |

En plus : le **rapport de projet** [docs/Rapport_Scriptformer.docx](docs/Rapport_Scriptformer.docx) explique le jeu, l'architecture, les choix faits et ce qui n'a pas été réalisé.
La liste de tous les documents est dans [docs/README.md](docs/README.md).

## Lancer le jeu

Depuis le dossier `Scriptformer` (SDK .NET 10 nécessaire), sur Windows, Linux ou macOS :

```
dotnet build
dotnet run --project Platforms/DesktopGL -- Yahia
```

`DesktopGL` est la version OpenGL (elle marche partout). Il existe aussi une version Vulkan : `Platforms/DesktopVK`.

Pour jouer : écrire son script dans `Scriptformer/Data/Scripts/example.xml`, puis cliquer sur **Run** (ou Entrée) dans la fenêtre du jeu. Une solution du niveau est dans `Scriptformer/Data/Scripts/solution.xml`.

## Dossiers

| Dossier | Contenu |
|---|---|
| `Scriptformer` | le code, les données XML et les outils |
| `docs` | toute la documentation, le rapport (`Rapport_Scriptformer.docx`) et la vidéo de présentation (`Video.mp4`) |
| `docs/Diagrammes` | les diagrammes UML (classes et séquences) et le diagramme fonctionnel |
