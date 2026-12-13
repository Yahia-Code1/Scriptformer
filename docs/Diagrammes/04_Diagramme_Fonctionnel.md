# Diagramme fonctionnel : déroulement d'une partie

Ce diagramme montre le déroulement d'une partie, du lancement du jeu à la fin.
Les étapes en pointillés étaient prévues dans le cahier des charges mais **ne sont pas réalisées**.

```mermaid
flowchart TD
    A([Lancement du jeu avec le nom du joueur]) --> P["Chargement du profil<br/>Players/nom.xml (XmlSerializer)<br/>ou création d'un profil vide"]
    P --> B["Chargement du niveau<br/>Level_01.xml + tileset.xml<br/>(XmlReader + XSD)"]
    B --> C["Écran de jeu : niveau à gauche,<br/>panneau à droite, message de bienvenue"]
    C --> D["Le joueur écrit son script<br/>dans Data/Scripts/example.xml"]
    D --> E{{"Run (bouton ou Entrée)"}}
    E --> F{"Script valide ?<br/>(Script.xsd)"}
    F -- non --> G["SCRIPT REFUSÉ<br/>erreur + numéro de ligne"]
    G --> D
    F -- oui --> H["Retour au départ du niveau<br/>C'EST PARTI !"]
    H --> I["Exécution image par image<br/>(commande en cours,<br/>gravité, créature)"]
    I --> J{"Que se passe-t-il ?"}
    J -- "générateur<br/>détruit" --> K["Message : pièges électriques coupés"]
    K --> I
    J -- "pics, créature<br/>ou piège" --> L["WASTED + cause"]
    L --> D
    J -- "plus de<br/>commandes" --> M["SCRIPT TERMINÉ<br/>sortie non atteinte"]
    M --> D
    J -- "Stop<br/>(bouton ou S)" --> N["ARRÊTÉ<br/>niveau figé"]
    N --> D
    J -- "sortie<br/>atteinte" --> O["+100 points<br/>+50 si générateur détruit"]
    O --> P2{"Générateur détruit ?"}
    P2 -- oui --> Q["BONNE FIN"]
    P2 -- non --> R["MAUVAISE FIN"]
    Q --> SV["Partie ajoutée au profil,<br/>profil enregistré (XmlSerializer)"]
    R --> SV
    SV --> S{{"Reset (bouton ou R)"}}
    S --> T["Nouvelle partie, score à 0"]
    T --> D
    D -.-> Q1["Fermeture du jeu en cours de partie"]
    Q1 --> AB["Partie enregistrée comme abandonnée"]

    X1["Menu principal"]:::todo -.-> X2["Choisir son profil à l'écran"]:::todo
    X2 -.-> X3["Reprendre une partie en cours"]:::todo
    X3 -.-> B
    O -.-> X4["Niveau suivant (niveaux 2 et 3)"]:::todo

    classDef todo stroke-dasharray: 5 5,color:#888,fill:#f4f4f4
```

| Étape | Réalisée ? |
|---|---|
| Chargement ou création du profil (nom donné au lancement) | oui |
| Chargement du niveau, écran de jeu, script, Run / Stop / Reset | oui |
| Mort, script terminé, sortie, score, bonne et mauvaise fin | oui |
| Sauvegarde de la partie finie dans le profil | oui |
| Sauvegarde d'une partie abandonnée quand on ferme le jeu | oui |
| Nouvelle partie avec Reset après la fin | oui |
| Menu principal, choix du profil à l'écran | non |
| Reprendre une partie en cours au même endroit | non |
| Niveaux suivants (un seul niveau existe) | non |
