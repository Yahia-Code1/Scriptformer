# Scriptformer : cahier des charges

**Version :** 1.1 (mise à jour pour décrire le jeu tel qu'il est réalisé)
**Date :** 13 décembre 2026
**Type :** jeu de plateforme 2D, 1 joueur, sans réseau
**Technologies :** C#, MonoGame, XML (XSD, DOM, XPath, XmlReader, XSLT, sérialisation)
**Systèmes :** Windows, Linux et macOS (version OpenGL `DesktopGL`) ; une version Vulkan (`DesktopVK`) existe aussi

## 1. Présentation

Un petit personnage est enfermé dans le château d'un savant fou. Il doit atteindre la porte de sortie en évitant les pics, une créature et un piège électrique.

Le joueur ne contrôle pas le personnage au clavier. Il écrit à l'avance une liste de commandes dans un fichier XML (`Data/Scripts/example.xml`), puis il lance le script. Le jeu vérifie le script, puis le personnage exécute les commandes une par une.

Le but est de prévoir les bons mouvements avant de lancer le script.

## 2. Le niveau

- Le jeu contient **un niveau** : `Data/Levels/Level_01.xml`, nommé « Introduction ».
- Le niveau fait 20 × 15 cases, une case fait 32 pixels. Il tient sur un seul écran.
- Il est vu de côté et contient : un point de départ, deux plateformes, des pics, une créature, un piège électrique, un générateur et une sortie.
- Le niveau et le jeu de tuiles (`Data/Tiles/tileset.xml`) sont décrits en XML et vérifiés avec leur schéma XSD au chargement.

## 3. Les commandes du script

Le script commence par `<script xmlns="http://www.example.org/script">`. Les commandes sont exécutées dans l'ordre.

| Commande | Rôle |
|---|---|
| `<left distance="n"/>` | marcher de n cases vers la gauche |
| `<right distance="n"/>` | marcher de n cases vers la droite |
| `<jump/>` | sauter |
| `<crouch/>` | se baisser |
| `<stand/>` | se relever |
| `<wait frames="n"/>` | attendre n images |
| `<interact/>` | détruire le générateur s'il est assez proche |

Règles :

- `n` est un entier positif (distance : 100 au maximum, attente : 3600 images au maximum).
- Le jeu tourne à **60 images par seconde** : `<wait frames="60"/>` attend 1 seconde.
- Le personnage marche à 4 cases par seconde. Un mur l'arrête et la commande se termine.
- Le saut monte d'environ 3,5 cases. La commande suivante démarre tout de suite : `<jump/>` puis `<right distance="2"/>` fait un saut vers la droite.
- Pas de double saut : un `<jump/>` en l'air est ignoré. Il faut parfois ajouter un `<wait/>` pour attendre l'atterrissage.
- Baissé, le personnage fait 1 case de haut au lieu de 2. Il ne peut pas sauter baissé. `<stand/>` ne marche pas sous un plafond.
- `<interact/>` ne fait rien si le générateur est loin (plus d'une case).
- Pas de boucles, pas de conditions, pas de commandes en parallèle.

## 4. L'écran de jeu

La fenêtre a deux zones :

- **À gauche :** le niveau.
- **À droite :** un panneau avec le score, le nombre de tentatives et de morts, l'état du script, les boutons, un message, la commande en cours, le nom du joueur et son record.

Le nom du joueur est donné au lancement : `dotnet run --project Platforms/DesktopGL -- Yahia` (sans nom : `Joueur`). La même commande avec `Platforms/DesktopVK` lance la version Vulkan.

| Bouton | Touche | Action |
|---|---|---|
| Run | Entrée | relit le fichier du script, le vérifie et le lance depuis le début du niveau |
| Stop | S | arrête le script ; le niveau reste figé |
| Reset | R | remet le niveau à zéro ; après la fin de la partie, commence une nouvelle partie |
| | Échap | quitte le jeu |

Il n'y a pas d'éditeur de texte dans la fenêtre : on modifie le fichier `example.xml` avec un éditeur, on enregistre, puis on clique sur Run.

## 5. Vérification du script

Avant de lancer le script, le jeu le vérifie avec le schéma `Script.xsd` :

- XML mal formé, commande inconnue, attribut manquant ou valeur interdite : le script est **refusé**, le personnage ne bouge pas, et le message montre l'erreur avec son numéro de ligne.
- Script correct : les commandes sont lues avec DOM + XPath, puis exécutées.

Les messages d'erreur détaillés viennent de .NET et peuvent être en anglais.

## 6. Règles du jeu

- **Sol, murs, plateformes :** solides, on ne les traverse pas.
- **Pics :** les toucher tue le personnage.
- **Créature :** elle fait des allers-retours horizontaux, toujours de la même façon à chaque tentative. La toucher tue le personnage.
- **Piège électrique :** il tue le personnage tant que le générateur fonctionne.
- **Générateur :** on le détruit avec `<interact/>` quand on est à côté. Les pièges électriques s'éteignent. Il est facultatif.
- **Sortie :** la toucher termine le niveau.
- **Tomber hors du niveau :** mort (en pratique les murs l'empêchent dans ce niveau).

Quand le personnage meurt, le script s'arrête. Le joueur corrige son script et clique sur Run : le niveau repart de son état de départ. Il n'y a pas de pénalité pour les morts.

## 7. Score et fins

- **100 points** pour atteindre la sortie.
- **50 points** de plus si le générateur est détruit.
- Score maximum : **150 points**.
- Générateur détruit : **bonne fin**. Générateur intact : **mauvaise fin**.

## 8. Profil et sauvegarde

- Chaque joueur a un profil : `Data/Saves/Players/<nom>.xml` (schéma `Player.xsd`).
- Le profil contient : le nom, la date de création, les statistiques (parties jouées, meilleur score, score total, tentatives, morts), les niveaux terminés et la liste des parties.
- Au lancement, le profil est chargé ; s'il n'existe pas, il est créé.
- Quand la sortie est atteinte (fin de partie), la partie est ajoutée au profil (date, score, résultat, fin, générateur détruit, tentatives, morts) et le profil est enregistré.
- Si on ferme le jeu au milieu d'une partie commencée, elle est enregistrée comme **abandonnée** (score 0, pas de fin).
- Le joueur est ajouté à `Data/Saves/players.xml`, qui sert aux rapports XSLT (liste des parties, meilleurs scores, page du joueur).
- Lecture et écriture : **sérialisation C#** avec `XmlSerializer` (classes de `Source/Saving`).

Pas fait : choisir son profil dans un menu, et reprendre une partie en cours au même endroit (l'élément `savedGame` est lu s'il existe, mais le jeu ne l'écrit pas).

## 9. Messages au joueur

Le jeu affiche un message dans le panneau et un grand titre au-dessus du niveau :

| Situation | Titre | Message (résumé) |
|---|---|---|
| démarrage du script | C'EST PARTI ! | numéro de la tentative et nombre de commandes |
| générateur détruit | (pas de titre) | les pièges électriques sont coupés |
| mort | WASTED | la cause : pics, créature ou piège électrique |
| sortie avec générateur détruit | BONNE FIN | +150 points, partie enregistrée dans le profil |
| sortie sans générateur détruit | MAUVAISE FIN | +100 points, conseil pour la bonne fin, partie enregistrée |
| script fini sans atteindre la sortie | SCRIPT TERMINÉ | ajouter des commandes |
| bouton Stop | ARRÊTÉ | Run pour relancer, Reset pour recommencer |
| script incorrect | SCRIPT REFUSÉ | l'erreur avec sa ligne |

## 10. Graphismes

- Textes écrits avec la police Roboto, fournie avec le projet (licence Apache 2.0).
- Images en pixel art 16 × 16 affichées en 32 × 32 : personnage (debout et baissé), créature, sol, mur, plateforme, pics, piège (allumé / éteint), générateur (intact / cassé), porte de sortie, fond en briques.
- Petits effets : la créature rebondit, le piège fait des étincelles, la sortie brille, le générateur cassé fume, le personnage devient rouge quand il meurt.

## 11. Données XML et technologies

Le détail (où et pourquoi) est dans `Technologies_XML.md`.

| Technologie | Où | Pourquoi |
|---|---|---|
| XML | `Data/Levels`, `Data/Tiles`, `Data/Scripts`, `Data/Saves` | niveau, tuiles, scripts du joueur, profils des joueurs, liste des joueurs et des parties |
| XSD | `Data/Schemas` (6 schémas) | vérifier les fichiers XML (niveau, tuiles, script, joueur, liste des joueurs, liste des parties) |
| `XmlReader` | `LevelLoader`, `ScriptParser` | lire le niveau et le jeu de tuiles en les validant ; valider le script et noter les lignes |
| DOM + XPath | `ScriptParser`, outil `ReportBuilder` | retrouver les commandes du script (`/sc:script/*`) ; lire la liste des joueurs pour faire une page par joueur |
| Sérialisation C# | `Source/Saving` (`SaveManager`, `PlayerProfile`) | charger et enregistrer les profils et la liste des joueurs avec `XmlSerializer` |
| XSLT | `Data/Xslt` + `ReportGenerator` | page HTML d'un joueur, fichier XML de toutes les parties, page HTML des meilleurs scores |
| Programme de validation | `Tools/XmlValidator` | vérifier tous les fichiers XML avec leur schéma |

## 12. Ce qui est fait et ce qui manque

**Fait :**

- un niveau complet, qu'on peut finir avec les deux fins (voir `Data/Scripts/solution.xml`) ;
- les 7 commandes et la vérification du script ;
- les boutons et les touches Run / Stop / Reset ;
- les collisions, les pics, la créature, le piège électrique et le générateur ;
- le score, les messages et les deux fins ;
- les profils des joueurs et la sauvegarde des parties finies ou abandonnées (sérialisation C#) ;
- les outils : tests console, validation XML, rapports XSLT.

**Pas fait (prévu au départ) :**

- trois niveaux (il n'y en a qu'un) ;
- un éditeur de script dans la fenêtre ;
- un menu principal, un écran pour choisir son profil et un écran de résultats séparé (le nom du joueur est donné au lancement) ;
- la reprise d'une partie en cours au même endroit.

Le jeu n'a pas de sons : ils n'étaient pas prévus au départ.

Les profils `Willy` et `Yahia` de `Data/Saves` sont des **exemples écrits à la main** (pour tester les schémas et les XSLT). Les autres profils sont écrits par le jeu.
