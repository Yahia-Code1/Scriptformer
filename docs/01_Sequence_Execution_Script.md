# Diagramme de séquence 1 — Lancer un script

Le joueur a écrit son script dans `Data/Scripts/example.xml` et clique sur **Run** (ou appuie sur Entrée).

```mermaid
sequenceDiagram
    actor Joueur
    participant Game1 as Game1 (interface)
    participant GC as GameController
    participant Parser as ScriptParser
    participant Runner as ScriptRunner
    participant World as GameWorld

    Joueur->>Game1: clique sur Run
    Game1->>Game1: lit le fichier example.xml
    Game1->>GC: Run(texte du script)
    GC->>Parser: Parse(texte)
    Parser->>Parser: validation XSD (XmlReader)

    alt Script incorrect
        Parser-->>GC: liste des erreurs (avec les lignes)
        GC-->>Game1: message "Script refusé" + erreur
        Game1-->>Joueur: titre SCRIPT REFUSÉ
    else Script correct
        Parser->>Parser: lecture des commandes (DOM + XPath)
        Parser-->>GC: liste des commandes
        GC->>Runner: Start(commandes)
        Runner->>World: Reset() (retour au départ)
        GC-->>Game1: message "C'est parti !"
        loop à chaque image (60 par seconde)
            Game1->>GC: Update()
            GC->>Runner: Update()
            Runner->>World: commande en cours (marcher, sauter...)
            Runner->>World: Update() (gravité, créature, collisions)
        end
    end
```
