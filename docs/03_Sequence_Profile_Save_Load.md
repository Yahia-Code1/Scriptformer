```mermaid
sequenceDiagram
    actor Joueur
    participant Interface
    participant Donnees as Gestionnaire de données
    participant Session as Session de jeu

    Joueur->>Interface: Choisir ou créer un profil
    Interface->>Donnees: Charger ou créer le profil
    Donnees-->>Interface: Renvoyer le profil

    Joueur->>Interface: Choisir Nouvelle partie ou Charger
    alt Nouvelle partie
        Interface->>Session: Créer une session
    else Charger une partie
        Interface->>Donnees: Charger la sauvegarde
        Donnees-->>Interface: Renvoyer les données sauvegardées
        Interface->>Session: Restaurer la session
    end

    Session-->>Interface: Confirmer la session prête
    Interface-->>Joueur: Afficher la partie

    loop Pendant la partie, lorsque la progression change
        Interface->>Donnees: Sauvegarder la progression
        Donnees-->>Interface: Confirmer la sauvegarde
    end

    opt Fin ou abandon de la partie
        Interface->>Donnees: Enregistrer le résultat
        Donnees-->>Interface: Confirmer l'enregistrement
    end
```
