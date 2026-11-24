```mermaid
sequenceDiagram
    actor Joueur
    participant Interface
    participant Jeu as Logique du jeu
    participant Moteur as Moteur de script
    participant Niveaux as Gestionnaire de niveaux
    participant Session as Session de jeu

    Interface->>Jeu: Mettre à jour le niveau
    Jeu->>Jeu: Vérifier les collisions et la sortie

    alt Le joueur touche un danger
        Jeu-->>Interface: Signaler la défaite
        Interface->>Moteur: Arrêter le script
        Interface->>Niveaux: Recommencer le niveau
        Niveaux-->>Interface: Niveau réinitialisé
        Interface-->>Joueur: Afficher le niveau à rejouer
    else Le joueur atteint la sortie
        Jeu-->>Interface: Signaler la réussite
        Interface->>Moteur: Arrêter le script
        Interface->>Session: Valider le niveau et le score
        alt Il reste des niveaux
            Interface->>Niveaux: Charger le niveau suivant
            Niveaux-->>Interface: Nouveau niveau prêt
            Interface-->>Joueur: Afficher le niveau suivant
        else Tous les niveaux sont terminés
            Session->>Session: Déterminer la fin du jeu
            Session-->>Interface: Résultat final
            Interface-->>Joueur: Afficher la fin du jeu
        end
    end
```
