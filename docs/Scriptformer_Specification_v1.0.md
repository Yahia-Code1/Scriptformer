# Scriptformer — Spécification du jeu

**Version :** 1.0  
**Date :** 20 novembre 2026  
**Type :** jeu de plateforme 2D 
**Joueurs :** 1  
**Réseau :** aucun  
**Technologies principales :** XML, C# et MonoGame

## 1. Présentation

Le joueur contrôle un petit personnage enfermé dans le château d'un savant fou. Il doit trouver la sortie de chaque niveau en évitant les pièges et les créatures.

Le joueur ne contrôle pas directement le personnage avec le clavier. Il écrit une suite de commandes dans un éditeur XML placé à droite de l'écran. Le jeu vérifie le script, puis un interpréteur fait exécuter les commandes au personnage.

Le but est de prévoir les bons mouvements avant de lancer le script.

## 2. Structure du jeu

- Le jeu contient **3 niveaux fixes**, créés à la main.
- Chaque niveau tient sur **un seul écran** : il n'y a pas de défilement de la caméra.
- Les niveaux sont vus de côté, comme dans un jeu de plateforme classique.
- Chaque niveau contient un point de départ, une sortie, des plateformes, des obstacles, des créatures et un générateur.
- Les niveaux sont décrits dans des fichiers XML.
- La difficulté augmente progressivement :
  - **Niveau 1 :** déplacements et sauts simples.
  - **Niveau 2 :** timing, créatures et obstacles supplémentaires.
  - **Niveau 3 :** combinaison des mécaniques et utilisation du générateur.

## 3. Commandes XML

Le script utilise la racine `<script>`. Les commandes sont écrites dans l'ordre où elles doivent être exécutées.

| Commande | Rôle | Attribut |
|---|---|---|
| `<left distance="n"/>` | Aller à gauche | Distance en cases |
| `<right distance="n"/>` | Aller à droite | Distance en cases |
| `<jump/>` | Effectuer un saut | Aucun |
| `<crouch/>` | Se baisser | Aucun |
| `<stand/>` | Se relever | Aucun |
| `<wait frames="n"/>` | Attendre | Nombre d'images |
| `<interact/>` | Interagir avec un objet proche | Aucun |

Exemple :

```xml
<script>
    <right distance="3"/>
    <jump/>
    <right distance="2"/>
    <wait frames="30"/>
    <interact/>
</script>
```

Règles des commandes :

- `n` doit être un entier positif.
- Une case correspond à **32 pixels**.
- Les commandes sont lancées l'une après l'autre. Il n'y a pas de boucles, de conditions ou de commandes parallèles.
- Le saut démarre une trajectoire de hauteur et de durée fixes. La commande suivante peut commencer pendant que le personnage est encore en l'air. Cela permet, par exemple, d'écrire `<jump/>` puis `<right distance="2"/>` pour sauter vers la droite.
- Il n'est pas possible de commencer un nouveau saut pendant un saut déjà en cours.
- Se baisser réduit la hauteur de la zone de collision du personnage. Il reste baissé jusqu'à la commande `<stand/>`.
- Attendre ne déplace pas volontairement le personnage, mais la gravité et les créatures continuent d'agir.
- Le jeu fonctionne à **60 images par seconde**. La commande `wait` utilise ce nombre d'images.
- `interact` agit sur le générateur si le personnage est assez proche. Sinon, rien ne se passe.
- Si un obstacle solide bloque le personnage, son déplacement s'arrête devant l'obstacle et la commande se termine.

## 4. Éditeur et exécution du script

L'écran de jeu comporte deux zones :

- **À gauche :** le niveau et le personnage.
- **À droite :** l'éditeur de script XML.

L'éditeur propose les actions suivantes :

- **Run :** vérifier et lancer le script.
- **Stop :** arrêter l'exécution et figer le niveau à l'état actuel.
- **Reset :** replacer le personnage et les éléments du niveau à leur état de départ, puis permettre une nouvelle tentative.

Avant l'exécution, le jeu vérifie que le XML est correct et respecte son schéma XSD.

- Si le XML est incorrect, le script ne démarre pas et un message d'erreur est affiché.
- Si une commande est inconnue ou si un attribut manque ou est incorrect, une erreur est affichée, avec la ligne si elle est disponible.
- Si le script est valide, les commandes sont exécutées dans l'ordre.
- Si le script se termine sans atteindre la sortie, le jeu arrête la simulation et indique que la sortie n'a pas été atteinte. Le joueur peut modifier son script et recommencer.
- Le texte du script reste dans l'éditeur après une mort ou une remise à zéro, afin que le joueur puisse le corriger.

## 5. Personnage, obstacles et créatures

### Personnage

- Le personnage se déplace à gauche et à droite.
- Il peut sauter, se baisser et se relever.
- La gravité le ramène au sol après un saut.
- Il ne peut pas traverser les plateformes, les murs ou les autres obstacles solides.
- Tomber hors des limites du niveau entraîne sa mort.

### Obstacles

Il existe deux catégories :

- **Obstacles solides :** murs et plateformes. Ils bloquent le déplacement.
- **Obstacles dangereux :** par exemple des pics ou du feu. Les toucher tue le personnage.

### Créatures

- Le jeu utilise un seul type de créature dans la première version.
- Plusieurs créatures de ce type peuvent apparaître dans un niveau.
- Elles suivent un trajet horizontal défini dans le niveau.
- Leur mouvement est prévisible et identique à chaque nouvelle tentative.
- Toucher une créature tue le personnage.

### Mort et nouvelle tentative

Quand le personnage touche un piège, une créature ou tombe hors du niveau :

1. L'exécution du script s'arrête.
2. Un message de mort apparaît.
3. Le niveau revient à son état initial : personnage, créatures et générateur.
4. Le script reste dans l'éditeur pour être corrigé.
5. Le joueur peut lancer une nouvelle tentative.

Il n'y a pas de pénalité de score liée au nombre de morts.

## 6. Générateur

- Chaque niveau contient un générateur et au moins un piège électronique contrôlé par ce générateur.
- Le générateur est facultatif : le joueur peut atteindre la sortie sans le détruire.
- Le joueur doit être assez proche et lancer `<interact/>` pour le détruire.
- Une seule interaction réussie suffit.
- Quand le générateur est détruit, les pièges électroniques du niveau sont désactivés.
- L'état du générateur est conservé dans la progression sauvegardée.
- Détruire les trois générateurs donne la bonne fin. Si au moins un générateur reste intact, le joueur obtient l'autre fin.

## 7. Sortie, victoire et score

- Toucher la sortie termine immédiatement le niveau si le personnage est vivant.
- Le joueur passe ensuite au niveau suivant.
- Après le troisième niveau, le jeu affiche une des deux fins selon l'état des générateurs.

Score :

- **100 points** pour terminer un niveau.
- **50 points supplémentaires** pour détruire le générateur de ce niveau.
- Le score total est conservé pendant la partie.
- Le score maximum d'une partie est de **450 points**.

## 8. Profil, sauvegarde et historique

Au lancement, le joueur peut créer un profil ou choisir un profil existant en saisissant son nom.

Le profil contient au minimum :

- Le nom du joueur.
- Le nombre de parties jouées.
- Le meilleur score.
- Le score total ou les statistiques utiles.
- Les niveaux terminés.

Le jeu sauvegarde automatiquement la progression : niveau actuel, score, niveaux terminés et générateurs détruits dans les niveaux terminés. Après le chargement, la partie reprend au début du niveau en cours, avec ce niveau dans son état initial. La position exacte du personnage, l'état du générateur du niveau en cours et l'exécution du script ne sont pas restaurés.

Chaque partie terminée (ou abandonnée par le joueur) est ajoutée à l'historique avec le nom du joueur, la date, le score et le résultat. Les meilleurs scores sont conservés et classés du plus élevé au plus faible.

## 9. Écrans du jeu

Le jeu contient quatre écrans principaux :

1. **Menu principal :** Nouvelle partie, Charger une partie, Meilleurs scores, Quitter.
2. **Profil :** saisir ou choisir le nom du joueur.
3. **Jeu :** niveau à gauche et éditeur XML à droite.
4. **Résultats :** score, résultat du niveau ou de la partie et fin obtenue.

## 10. Données XML et technologies demandées

Le projet utilise les technologies XML demandées dans le cours :

| Technologie | Utilisation dans Scriptformer |
|---|---|
| XML | Scripts, configuration des niveaux, profils, sauvegardes et historique. |
| XSD | Vérifier la structure et les valeurs des fichiers XML. |
| DOM et XPath | Lire et rechercher les commandes du script XML. |
| `XmlReader` | Lire les fichiers de configuration des niveaux. |
| Sérialisation C# | Sauvegarder et restaurer des objets du jeu. Les objets sérialisés comprennent des listes ou tableaux, des énumérations, des données en lecture seule et des données modifiables. |
| XSLT | Générer une page HTML pour un joueur et ses parties, un fichier XML récapitulatif des parties, et une page HTML des meilleurs scores. |

Un programme C# de validation des documents XML est également fourni. Il vérifie leur conformité avec les schémas XSD.

## 11. Limites de la première version

Pour garder un projet réalisable, la première version ne contient pas :

- De mode multijoueur ou de fonctions réseau.
- De contrôle direct du personnage au clavier pendant le jeu.
- De caméra avec défilement.
- De création automatique de niveaux.
- De comportements complexes ou aléatoires pour les créatures.
- De boucles, de conditions ou de commandes parallèles dans les scripts.
- D'autres commandes que les sept commandes définies dans cette spécification.

## 12. Critères de réussite

La première version est considérée comme fonctionnelle lorsque :

- Les trois niveaux peuvent être chargés et terminés.
- Le joueur peut écrire, vérifier et exécuter un script XML.
- Les sept commandes fonctionnent comme décrit.
- Les obstacles solides bloquent le personnage et les dangers provoquent sa mort.
- Les créatures se déplacent et peuvent provoquer la mort du personnage.
- Le générateur peut être détruit et désactive les pièges électroniques du niveau.
- Les deux fins sont accessibles selon les générateurs détruits.
- Les profils, sauvegardes, historique et meilleurs scores fonctionnent.
- Les technologies XML, XSD, DOM/XPath, `XmlReader`, sérialisation et XSLT sont réellement utilisées.
