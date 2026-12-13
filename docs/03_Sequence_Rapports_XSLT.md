# Diagramme de séquence 3 — Créer les rapports avec XSLT

L'outil `ReportBuilder` (dans `Tools`) crée les rapports à partir des fichiers de `Data/Saves`.
Commande : `dotnet run --project Tools/ReportBuilder`.

```mermaid
sequenceDiagram
    actor Dev as Développeur
    participant RB as ReportBuilder
    participant RG as ReportGenerator
    participant XSLT as Feuilles XSLT
    participant Files as Data/Saves et Reports

    Dev->>RB: lance l'outil
    RB->>RG: Transform(GamesIndex.xsl, players.xml, games.xml)
    RG->>XSLT: GamesIndex.xsl ouvre chaque fichier joueur avec document()
    XSLT-->>Files: games.xml (joueur, date, score de chaque partie)
    RB->>RG: Transform(HighScores.xsl, games.xml, HighScores.html)
    RG->>XSLT: tri des parties par score décroissant
    XSLT-->>Files: Reports/HighScores.html
    RB->>Files: lit players.xml (DOM + XPath : /ps:players/ps:player)
    loop pour chaque joueur de players.xml
        RB->>RG: Transform(PlayerPage.xsl, Players/nom.xml, Player_nom.html)
        XSLT-->>Files: Reports/Player_nom.html
    end
```

Les fichiers joueurs (`Data/Saves/Players/*.xml`) sont écrits par le jeu à la fin de chaque partie (voir `05_Sequence_Sauvegarde_Profil.md`). `Willy.xml` et `Yahia.xml` sont des exemples écrits à la main.
