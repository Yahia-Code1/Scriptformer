# Diagramme fonctionnel — Déroulement d'une partie

Ce diagramme montre le déroulement d'une partie, du lancement du jeu à la fin.
Les étapes en pointillés étaient prévues dans le cahier des charges mais **ne sont pas réalisées**.

```mermaid
flowchart TD
    A([Lancement du jeu]) --> B["Chargement du niveau<br/>Level_01.xml + tileset.xml<br/>(XmlReader + XSD)"]
    B --> C["Écran de jeu : niveau à gauche,<br/>panneau à droite, message de bienvenue"]
    C --> D["Le joueur écrit son script<br/>dans Data/Scripts/example.xml"]
    D --> E{{"Run (bouton ou Entrée)"}}
    E --> F{"Script valide ?<br/>(Script.xsd)"}
    F -- non --> G["SCRIPT REFUSÉ<br/>erreur + numéro de ligne"]
    G --> D
    F -- oui --> H["Retour au départ du niveau<br/>C'EST PARTI !"]
    H --> I["Exécution image par image :<br/>commande en cours, gravité, créature"]
    I --> J{"Que se passe-t-il ?"}
    J -- "générateur détruit" --> K["Message : pièges électriques coupés"]
    K --> I
    J -- "pics, créature<br/>ou piège" --> L["WASTED + cause"]
    L --> D
    J -- "plus de commandes" --> M["SCRIPT TERMINÉ<br/>sortie non atteinte"]
    M --> D
    J -- "Stop (bouton ou S)" --> N["ARRÊTÉ<br/>niveau figé"]
    N --> D
    J -- "sortie atteinte" --> O["+100 points<br/>+50 si générateur détruit"]
    O --> P{"Générateur détruit ?"}
    P -- oui --> Q["BONNE FIN"]
    P -- non --> R["MAUVAISE FIN"]
    Q --> S{{"Reset (bouton ou R)"}}
    R --> S
    S --> T["Nouvelle partie, score à 0"]
    T --> D

    X1["Menu principal"]:::todo -.-> X2["Créer ou choisir un profil"]:::todo
    X2 -.-> X3["Charger une partie sauvegardée"]:::todo
    X3 -.-> B
    O -.-> X4["Niveau suivant (niveaux 2 et 3)"]:::todo
    O -.-> X5["Sauvegarde automatique<br/>et historique des parties"]:::todo

    classDef todo stroke-dasharray: 5 5,color:#888,fill:#f4f4f4
```

| Étape | Réalisée ? |
|---|---|
| Chargement du niveau, écran de jeu, script, Run / Stop / Reset | oui |
| Mort, script terminé, sortie, score, bonne et mauvaise fin | oui |
| Nouvelle partie avec Reset après la fin | oui |
| Menu principal, profil, chargement d'une partie | non |
| Niveaux suivants (un seul niveau existe) | non |
| Sauvegarde automatique et historique écrit par le jeu | non |
