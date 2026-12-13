# Scriptformer

Jeu de plateforme 2D en C# avec MonoGame, fait pour l'UE **Technologies XML** (L3 MIAGE, Université Grenoble Alpes).
On ne dirige pas le personnage au clavier : on écrit ses actions dans un script **XML**, puis on regarde s'il atteint la sortie.

**Équipe :** Wilkens Colin, Yahia Missouni, Dariya Baissaldina

**Dépôt GitLab :** https://gricad-gitlab.univ-grenoble-alpes.fr/missouny/scriptformer

```
git clone https://gricad-gitlab.univ-grenoble-alpes.fr/missouny/scriptformer.git
```

## Lancer le jeu

Depuis le dossier `Scriptformer` (SDK .NET 10 nécessaire), sur Windows, Linux ou macOS :

```
dotnet build
dotnet run --project Platforms/DesktopGL -- Yahia
```

`DesktopGL` est la version OpenGL (elle marche partout). Il existe aussi une version Vulkan : `Platforms/DesktopVK`.

## Dossiers

| Dossier | Contenu |
|---|---|
| `Scriptformer` | le code, les données XML et les outils |
| `docs` | toute la documentation, le rapport (`Rapport_Scriptformer.docx`) et la vidéo de présentation (`Video.mp4`) |

**La documentation complète commence ici : [docs/README.md](docs/README.md).**
