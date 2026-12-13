# Diagramme de séquence 2 — Collisions et fin d'une tentative

À chaque image, le monde avance puis vérifie si le personnage est mort ou s'il a atteint la sortie.

```mermaid
sequenceDiagram
    actor Joueur
    participant Game1 as Game1 (interface)
    participant GC as GameController
    participant Runner as ScriptRunner
    participant World as GameWorld
    participant Session as GameSession
    participant Save as SaveManager

    Game1->>GC: Update()
    GC->>Runner: Update()
    Runner->>World: Update()
    World->>World: physique du personnage et de la créature
    World->>World: pics ? créature ? piège électrique ? sortie ?

    alt Le personnage touche un danger
        World-->>Runner: état Dead + cause
        Runner-->>GC: PlayerDied
        GC-->>Game1: message "WASTED" + cause
        Game1-->>Joueur: titre WASTED, personnage en rouge
        Note over Joueur,Game1: le joueur corrige son script et clique sur Run
    else Le personnage touche la sortie
        World-->>Runner: état Completed
        Runner-->>GC: LevelCompleted
        GC->>Session: CompleteCurrentLevel(générateur détruit ?)
        Session-->>GC: points gagnés et fin (bonne ou mauvaise)
        GC->>GC: ajoute la partie au profil du joueur
        GC->>Save: Save(profil) (XmlSerializer)
        GC-->>Game1: message de fin + "partie enregistrée"
        Game1-->>Joueur: titre BONNE FIN ou MAUVAISE FIN
        Note over Joueur,Game1: Reset commence une nouvelle partie
    else Plus de commandes et sortie pas atteinte
        Runner-->>GC: ScriptEndedWithoutExit
        GC-->>Game1: message "sortie non atteinte"
        Game1-->>Joueur: titre SCRIPT TERMINÉ
    end
```

Il n'y a qu'un niveau : après la sortie, la partie est finie. Le passage à un niveau suivant n'est pas fait.
