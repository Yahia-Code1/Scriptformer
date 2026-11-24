```mermaid
sequenceDiagram
    actor Joueur
    participant Interface
    participant Moteur as Moteur de script
    participant Jeu as Logique du jeu

    Joueur->>Interface: Cliquer sur Exécuter
    Interface->>Moteur: Envoyer le script XML
    Moteur->>Moteur: Valider et lire le script

    alt Script invalide
        Moteur-->>Interface: Signaler les erreurs
        Interface-->>Joueur: Afficher les erreurs
    else Script valide
        Moteur-->>Interface: Confirmer le script
        Interface->>Moteur: Démarrer l'exécution
        loop Pour chaque commande
            Moteur->>Jeu: Exécuter la commande
            Jeu-->>Moteur: Confirmer l'exécution
        end
        Jeu-->>Interface: Renvoyer le résultat du niveau
        Interface-->>Joueur: Afficher le résultat
    end
```
