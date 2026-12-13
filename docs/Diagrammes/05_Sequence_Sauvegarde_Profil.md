# Diagramme de séquence 5 : charger et enregistrer le profil du joueur

Le joueur lance le jeu avec son nom : `dotnet run --project Platforms/DesktopGL -- Yahia` (ou `Platforms/DesktopVK` pour la version Vulkan).
Le profil est lu et écrit avec `XmlSerializer` (sérialisation C#).

```mermaid
sequenceDiagram
    actor Joueur
    participant Prog as Program
    participant Game1 as Game1 (interface)
    participant GC as GameController
    participant Save as SaveManager
    participant Files as Data/Saves

    Joueur->>Prog: lance le jeu avec son nom
    Prog->>Game1: new Game1(nom)
    Game1->>GC: new GameController(Data, Data/Saves, nom)
    GC->>Save: LoadOrCreate(Data/Saves, nom)
    alt le fichier Players/nom.xml existe
        Save->>Files: lit Players/nom.xml
        Save->>Save: Deserialize (XML -> PlayerProfile)
    else nouveau joueur
        Save->>Save: crée un profil vide
    end
    Save-->>GC: PlayerProfile
    GC-->>Game1: le panneau affiche le joueur et son record

    Note over Joueur,GC: le joueur lance ses scripts (diagrammes 1 et 2)

    alt la sortie est atteinte
        GC->>GC: AddGame(partie finie : score, fin, tentatives, morts)
        GC->>Save: Save(Data/Saves, profil)
    else le joueur ferme le jeu au milieu d'une partie
        Joueur->>Game1: ferme la fenêtre
        Game1->>GC: SaveAbandonedGame()
        GC->>GC: AddGame(partie abandonnée)
        GC->>Save: Save(Data/Saves, profil)
    end
    Save->>Save: Serialize (PlayerProfile -> XML)
    Save->>Files: écrit Players/nom.xml
    Save->>Files: ajoute le joueur dans players.xml (s'il n'y est pas)
```

Les fichiers écrits respectent `Player.xsd` et `Players.xsd` : on peut les vérifier avec `XmlValidator` et les utiliser avec les feuilles XSLT (`ReportBuilder`).
