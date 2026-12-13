# Documentation technique : classes et méthodes

Partie réalisée par Wilkens Colin : contrôleur, logique du jeu, moteur de script et rapports.
Ce document reprend les commentaires `///` du code source : il décrit chaque classe
publique et ses membres publics (propriétés, constructeurs, méthodes).

Le chargement des niveaux et les classes de données (`Source/Loaders`, `Source/Models`) sont décrits à la fin,
avec les programmes annexes (`Tools`). Leur diagramme est dans `docs/Diagrammes/Diagramme_de_classes_donnees.md`.
Les liens entre les classes sont dessinés dans `docs/Diagrammes/Diagramme_de_classes.md`.

## Interface (MonoGame)

### Game1  (classe, `Game1.cs`)

La fenêtre du jeu. Elle hérite de `Game` (MonoGame). Le niveau est dessiné à gauche, le panneau à droite.
Elle ne parle qu'au `GameController`.

| Membre | Rôle |
|---|---|
| `Game1(string playerName = "Joueur")` | Crée le `GameController` (qui charge le niveau et le profil du joueur) et choisit la taille de la fenêtre : niveau + panneau de 300 pixels. Un nom invalide est remplacé par `Joueur`. |
| `LoadContent()` | Charge les images et les polices de `Content` (police Roboto, avec un interligne de 21 pixels pour garder 6 lignes dans le cadre du message), et crée les trois boutons. |
| `Update(GameTime)` | À chaque image : lit la souris et le clavier (Run / Entrée, Stop / S, Reset / R, Échap), puis appelle `GameController.Update()`. Les touches ne comptent que si la fenêtre est active ; les clics comptent toujours. |
| `Draw(GameTime)` | Dessine le fond, les tuiles, la sortie, le générateur, les pièges, la créature, le personnage, puis le titre (WASTED, BONNE FIN...) et le panneau (avec le joueur et son record). |
| `OnExiting(object, ExitingEventArgs)` | Quand la fenêtre se ferme : demande au contrôleur d'enregistrer la partie si elle est abandonnée. |

Le script joué est `Data/Scripts/example.xml`. Il est relu à chaque clic sur Run.
Les profils sont enregistrés dans `Data/Saves` : celui du projet si on lance le jeu depuis le dossier `Scriptformer`, sinon celui copié à côté de l'exécutable.
Le nom du joueur vient de la ligne de commande (`Platforms/DesktopVK/Program.cs`, utilisé aussi par la version OpenGL `Platforms/DesktopGL`). Ce fichier active aussi le réglage SDL `SDL_MOUSE_FOCUS_CLICKTHROUGH` : sans lui, le clic qui met la fenêtre au premier plan était ignoré (il fallait cliquer deux fois sur Run).
Si le fichier du script est absent ou illisible, un texte vide est envoyé au contrôleur, qui affiche l'erreur (pas de plantage).
Petite astuce dans `Update` : on change la taille de la fenêtre d'un pixel puis on la remet, pendant les premières images.
Sans ça, la version Vulkan de MonoGame garde une image de 800 × 480 étirée dans la fenêtre. Avec la version OpenGL, ce changement de taille ne gêne pas.

Le jeu se compile en deux versions qui partagent tout le code : `Platforms/DesktopGL` (OpenGL, pour Windows, Linux et macOS) et `Platforms/DesktopVK` (Vulkan).

### Button  (classe, `UI/Button.cs`)

Un bouton cliquable : un rectangle de couleur avec un texte.

| Membre | Rôle |
|---|---|
| `Rectangle Area` | La zone du bouton, en pixels. |
| `string Label` | Le texte écrit sur le bouton. |
| `Color Color` | La couleur du bouton. |
| `bool IsEnabled` | Faux si le bouton ne sert à rien pour l'instant : il est alors grisé (Stop quand aucun script ne tourne). |
| `Button(Rectangle area, string label, Color color)` | Crée un bouton à une position donnée. |
| `bool IsClicked(MouseState mouse, MouseState previousMouse)` | Vrai si le bouton gauche de la souris vient d'être enfoncé sur le bouton. |
| `void Draw(SpriteBatch, Texture2D pixel, SpriteFont font, MouseState mouse)` | Dessine le bouton : plus clair sous la souris, gris s'il est désactivé. |

## Contrôleur

### GameController  (classe, `GameController.cs`)

Le chef d'orchestre du jeu : il relie le niveau, le moteur de script et la partie. L'interface (Game1) n'a besoin que de lui : bouton Run -> `Run(texte du script)`, bouton Stop -> `Stop()`, bouton Reset -> `Reset()`, à chaque image -> `Update()`, puis on affiche `World` et `Message`.

| Membre | Rôle |
|---|---|
| `GameSession Session` | La partie en cours : niveau, score et fin obtenue. Remplacée par une nouvelle partie quand on fait Reset après la fin. |
| `GameWorld World` | Le niveau « vivant », que l'interface dessine. |
| `string Message` | Le texte à afficher au joueur (démarrage, erreur, mort, générateur détruit, fin...). |
| `List<ScriptError> Errors` | Les erreurs du dernier script refusé (vide si le script était correct). |
| `int Attempts` | Nombre de scripts lancés pendant la partie. |
| `int Deaths` | Nombre de morts pendant la partie. |
| `ScriptRunState State` | Où en est l'exécution du script (prêt, en cours, arrêté, résultat). |
| `ScriptCommand CurrentCommand` | La commande en cours d'exécution (affichée dans le panneau), ou null. |
| `PlayerProfile Profile` | Le profil du joueur, sauvegardé à la fin de chaque partie (null si on ne sauvegarde pas, par exemple dans certains tests). |
| `GameController(string dataDir, string savesDir = null, string playerName = null)` | Crée la partie, charge le niveau (LevelLoader) et prépare le moteur de script. dataDir est le dossier Data du jeu. Si savesDir et playerName sont donnés, charge (ou crée) le profil du joueur. Si le fichier du profil est abîmé, le jeu démarre quand même, sans sauvegarde, et le message le signale. |
| `void Run(string scriptText)` | Bouton Run : vérifie le script puis le lance depuis le début du niveau. Refusé si la partie est finie. |
| `void Stop()` | Bouton Stop : fige le niveau. |
| `void Reset()` | Bouton Reset : remet le niveau à son état de départ. Si la partie est finie, commence une nouvelle partie (score à 0). |
| `void Update()` | À appeler une fois par image : fait avancer le script, annonce la destruction du générateur et traite le résultat (mort, sortie...). À la fin de la partie, ajoute la partie au profil et l'enregistre. |
| `void SaveAbandonedGame()` | À appeler quand le joueur quitte : si une partie est commencée et pas finie, elle est enregistrée comme abandonnée. |
| `string DeathText(DeathCause cause)` | *Statique.* La phrase qui explique la mort (pics, créature, piège électrique, chute). |

## Logique du jeu (Source/Gameplay)

### LevelState  (énumération, `Gameplay/GameWorld.cs`)

État d'une tentative sur le niveau.

Valeurs : `Playing` (la partie est en cours), `Dead` (le personnage est mort : il faut recommencer), `Completed` (le personnage a atteint la sortie)

### DeathCause  (énumération, `Gameplay/GameWorld.cs`)

Ce qui a tué le personnage, pour afficher le bon message.

Valeurs : `None`, `Spikes` (tuile mortelle de la grille), `Creature`, `ElectricTrap`, `Fall` (tombé hors du niveau)

### GameWorld  (classe, `Gameplay/GameWorld.cs`)

Le niveau « vivant » : il assemble la grille, le personnage, les créatures, les pièges, le générateur et la sortie, et applique les règles à chaque frame. Il est construit à partir des données lues par le LevelLoader (LevelData + TileSetData), mais ne lit jamais de XML lui-même. Utilisation, à chaque frame : 1. le moteur de script appelle les actions du joueur (MovePlayer, Jump, Crouch...) ; 2. puis on appelle Update() une fois.

| Membre | Rôle |
|---|---|
| `string LevelId` | Identifiant du niveau (attribut id du fichier XML). |
| `string LevelName` | Nom du niveau, à afficher au joueur. |
| `TileGrid Grid` | La grille des cases : sol, murs, plateformes et pics. |
| `Player Player` | Le personnage. |
| `Generator Generator` | Le générateur du niveau, qui alimente les pièges électroniques. |
| `Exit Exit` | La sortie du niveau. |
| `IReadOnlyList<Creature> Creatures` | Les créatures du niveau (lecture seule depuis l'extérieur). |
| `IReadOnlyList<Hazard> Hazards` | Les pièges du niveau (lecture seule depuis l'extérieur). |
| `LevelState State` | État de la tentative : en cours, mort ou réussie. |
| `DeathCause DeathCause` | Ce qui a tué le personnage (None s'il est vivant). |
| `int Frame` | nombre de frames depuis le début de la tentative |
| `GameWorld(LevelData level, TileSetData tileset)` | Construit le niveau à partir des données lues par le LevelLoader, puis le met dans son état initial. |
| `float MovePlayer(float dx)` | Déplacement horizontal ; renvoie la distance réellement parcourue. |
| `bool PlayerJump()` | Commande jump : renvoie true si le saut a démarré (refusé en l'air ou baissé). |
| `void PlayerCrouch()` | Commande crouch : le personnage se baisse. |
| `bool PlayerStand()` | Commande stand : renvoie true si le personnage a pu se relever (refusé sous un plafond). |
| `bool PlayerInteract()` | Commande interact : renvoie true si le générateur vient d'être détruit. |
| `void Update()` | Fait avancer le monde d'une frame : physique du personnage, créatures, puis vérification de la mort et de la sortie. |
| `void Reset()` | Remet le niveau dans son état initial : personnage, créatures et générateur (cf. spécification, section 5 « Mort et nouvelle tentative »). |

### Player  (classe, `Gameplay/Player.cs`)

Le personnage contrôlé par le script. Toutes les distances sont en cases, toutes les vitesses en cases PAR FRAME (le jeu tourne à 60 frames par seconde, cf. spécification). Le Player ne sait pas QUELLE commande s'exécute : il offre des actions (marcher, sauter, se baisser...) que le moteur de script appellera.

| Membre | Rôle |
|---|---|
| `float Width` | Largeur du personnage, en cases. |
| `float StandingHeight` | debout : 2 cases, comme la sortie et le générateur |
| `float CrouchingHeight` | baissé : 1 case |
| `float WalkSpeed` | 4 cases par seconde |
| `float JumpHeight` | hauteur du saut, en cases |
| `int JumpRiseFrames` | durée de la montée (0,5 s) |
| `float MaxFallSpeed` | < 1 case/frame : on ne peut pas traverser une case |
| `float JumpSpeed` | Vitesse verticale au moment du saut, calculée pour atteindre JumpHeight en JumpRiseFrames frames. |
| `float Gravity` | Accélération vers le bas à chaque frame, calculée à partir du saut. |
| `float X` | Position horizontale du bord gauche, en cases. |
| `float Y` | haut du personnage (Y vers le bas) |
| `float Height` | Hauteur actuelle : 2 cases debout, 1 case baissé. |
| `float VelocityY` | > 0 : il descend |
| `bool IsOnGround` | Vrai si le personnage est posé sur du solide. |
| `bool IsCrouching` | Vrai si le personnage est baissé. |
| `bool IsDead` | Vrai si le personnage est mort. |
| `Bounds Bounds` | Le rectangle occupé par le personnage, pour les collisions. |
| `bool IsInAir` | Vrai si le personnage est en l'air (saut ou chute). |
| `Player(int startX, int startY)` | startX, startY : la case de départ lue dans le niveau (playerStart). Le personnage a les pieds en bas de cette case. |
| `void Reset()` | Remet le personnage dans son état de départ (après une mort ou un Reset). |
| `float MoveHorizontally(float dx, TileGrid grid)` | Essaie de se déplacer horizontalement de dx cases (négatif = gauche). S'arrête contre un mur. Renvoie la distance réellement parcourue : si elle est plus petite que demandé, le personnage est bloqué. |
| `bool Jump()` | Lance un saut. Refusé en l'air (pas de double saut) ou baissé. |
| `void Crouch()` | Se baisse : la zone de collision devient moins haute, les pieds ne bougent pas. |
| `bool Stand(TileGrid grid)` | Se relève, seulement s'il y a la place au-dessus. Renvoie false si un plafond l'en empêche (il reste alors baissé). |
| `void Die()` | Le personnage meurt : il ne bouge plus jusqu'au prochain Reset. |
| `void DetectGround(TileGrid grid)` | Regarde s'il y a un sol solide juste sous les pieds, sans bouger le personnage. Sert au départ du niveau : sans ça, il se croirait en l'air à la première frame et un script qui commence par <jump/> ne sauterait pas. |
| `void UpdatePhysics(TileGrid grid)` | Applique la gravité, gère l'atterrissage, le plafond et la chute hors du niveau. |

### TileGrid  (classe, `Gameplay/TileGrid.cs`)

La grille du niveau, prête pour le jeu : pour chaque case, on sait si elle est vide, solide (on ne peut pas la traverser) ou mortelle. Construite une seule fois à partir de LevelData.TileMap et du tileset.

| Membre | Rôle |
|---|---|
| `int Width` | Largeur de la grille, en cases. |
| `int Height` | Hauteur de la grille, en cases. |
| `int TileSize` | en pixels (32), utile seulement pour l'affichage |
| `TileGrid(TileMapData map, TileSetData tileset)` | Construit la grille à partir de la carte et du tileset lus dans les fichiers XML. Si plusieurs couches se superposent, la collision la plus forte l'emporte. |
| `TileCollision GetCollision(int x, int y)` | Type de collision d'une case. En dehors de la grille : vide. |
| `bool IsSolid(int x, int y)` | Vrai si la case (x, y) bloque le personnage (sol, mur, plateforme). |
| `bool IsLethal(int x, int y)` | Vrai si la case (x, y) tue le personnage (pics). |
| `bool OverlapsSolid(Bounds b)` | Vrai si le rectangle recouvre au moins une case solide. |
| `bool OverlapsLethal(Bounds b)` | Vrai si le rectangle recouvre au moins une case mortelle. |

### Bounds  (structure, `Gameplay/Bounds.cs`)

Un rectangle exprimé en cases (pas en pixels). X, Y = coin haut-gauche ; Y augmente vers le bas, comme à l'écran.

| Membre | Rôle |
|---|---|
| `Bounds(float X, float Y, float Width, float Height)` | constructeur et propriétés |
| `float Right` | Abscisse du bord droit (X + Width). |
| `float Bottom` | Ordonnée du bord du bas (Y + Height) : l'axe Y descend. |
| `bool Intersects(Bounds other)` | Vrai si les deux rectangles se chevauchent (se toucher par un bord ne compte pas). |

### Creature  (classe, `Gameplay/Creature.cs`)

Une créature qui patrouille horizontalement, à vitesse constante, entre deux colonnes. Son mouvement ne dépend que du temps : il est identique à chaque tentative (cf. spécification). Elle ne subit pas la gravité et ne s'occupe pas du personnage : c'est le monde (GameWorld) qui vérifiera si elle le touche.

| Membre | Rôle |
|---|---|
| `string Id` | Identifiant de la créature (attribut id du fichier XML). |
| `float Width` | Largeur, en cases. |
| `float Height` | Hauteur, en cases. |
| `float Y` | pas de mouvement vertical |
| `float SpeedPerFrame` | en cases par frame |
| `float MinX` | position la plus à gauche du bord gauche |
| `float MaxX` | position la plus à droite du bord gauche |
| `float X` | Position horizontale actuelle du bord gauche, en cases. |
| `Direction Direction` | Sens de marche actuel (gauche ou droite). |
| `Bounds Bounds` | Le rectangle occupé par la créature, pour les collisions. |
| `Creature(CreatureData data)` | Crée la créature à partir des données du niveau. Refuse une patrouille incohérente. |
| `void Reset()` | Remet la créature à sa position et dans sa direction de départ. |
| `void Update()` | Avance d'une frame. Fait demi-tour en arrivant au bout de sa patrouille. |

### Hazard  (classe, `Gameplay/Hazard.cs`)

Un piège placé dans le niveau comme objet (les pics, eux, sont des tuiles de la grille). Un piège électronique est contrôlé par le générateur : il ne tue plus quand le générateur est détruit.

| Membre | Rôle |
|---|---|
| `string Id` | Identifiant du piège (attribut id du fichier XML). |
| `HazardType Type` | Type de piège (électronique). |
| `Bounds Bounds` | Le rectangle occupé par le piège. |
| `Hazard(HazardData data, Generator generator)` | Crée le piège et le relie au générateur qui l'alimente. |
| `bool IsActive` | Un piège électronique n'est actif que tant que son générateur est intact. |
| `bool Kills(Player player)` | Vrai si ce piège tue le personnage à cette frame. |

### Generator  (classe, `Gameplay/Generator.cs`)

Le générateur du niveau. Le joueur peut le détruire avec <interact/> s'il est assez proche. Une fois détruit, les pièges électroniques du niveau sont désactivés (cf. spécification, section 6).

| Membre | Rôle |
|---|---|
| `float InteractionRange` | Distance maximale (en cases) entre le personnage et le générateur pour interagir. |
| `string Id` | Identifiant du générateur (attribut id du fichier XML). |
| `Bounds Bounds` | le générateur ne bouge pas |
| `bool IsDestroyed` | Vrai une fois le générateur détruit par la commande interact. |
| `Generator(GeneratorData data)` | Crée le générateur à partir des données du niveau. |
| `bool IsInReach(Player player)` | Vrai si le personnage est assez proche : on agrandit la zone du générateur de InteractionRange de chaque côté, et on regarde si le personnage la touche. |
| `bool TryDestroy(Player player)` | Tentative de destruction (commande interact). Renvoie true si le générateur vient d'être détruit, false si le personnage est trop loin, mort, ou si c'est déjà fait. |
| `void Reset()` | Le générateur redevient intact quand le niveau recommence. |

### Exit  (classe, `Gameplay/Exit.cs`)

La sortie : la toucher vivant termine immédiatement le niveau (cf. spécification, section 7).

| Membre | Rôle |
|---|---|
| `string Id` | Identifiant de la sortie (attribut id du fichier XML). |
| `Bounds Bounds` | Le rectangle occupé par la sortie. |
| `Exit(ExitData data)` | Crée la sortie à partir des données du niveau. |
| `bool IsReachedBy(Player player)` | Vrai si le personnage, vivant, touche la sortie. |

### GameEnding  (énumération, `Gameplay/GameSession.cs`)

La fin obtenue quand la partie est terminée (None tant qu'elle ne l'est pas). Les attributs `[XmlEnum]` donnent le nom écrit dans les profils : `none`, `good`, `bad`.

Valeurs : `None`, `Good` (tous les générateurs ont été détruits), `Bad` (au moins un générateur est resté intact)

### GameSession  (classe, `Gameplay/GameSession.cs`)

Une partie : l'enchaînement des niveaux, le score et la fin obtenue. Ne lit et n'écrit aucun fichier. La progression est linéaire : les niveaux terminés sont toujours ceux AVANT le niveau en cours. Il suffit donc de retenir le niveau en cours et, pour chaque niveau terminé, si son générateur a été détruit. Le score se recalcule à partir de ça.

| Membre | Rôle |
|---|---|
| `int LevelCount` | Nombre de niveaux de la partie (1 dans notre version). |
| `int PointsPerLevel` | Points gagnés en terminant un niveau. |
| `int PointsPerGenerator` | Points supplémentaires si le générateur du niveau a été détruit. |
| `int MaxScore` | 150 avec un niveau |
| `int CurrentLevelNumber` | Numéro du niveau à jouer, à partir de 1 (LevelCount + 1 quand la partie est finie). |
| `bool IsFinished` | Vrai quand tous les niveaux sont terminés. |
| `int CompletedLevelCount` | Nombre de niveaux terminés. |
| `string CurrentLevelFileName` | Nom du fichier du niveau en cours, comme dans Data/Levels (Level_01.xml...). |
| `int DestroyedGeneratorCount` | Nombre de générateurs détruits dans les niveaux terminés. |
| `int Score` | 100 points par niveau terminé, 50 de plus par générateur détruit. |
| `GameEnding Ending` | La fin obtenue : bonne si tous les générateurs sont détruits, mauvaise sinon (None tant que la partie continue). |
| `IReadOnlyList<int> CompletedLevels` | Numéros des niveaux terminés (1, 2...). |
| `IReadOnlyList<int> LevelsWithDestroyedGenerator` | Numéros des niveaux terminés dont le générateur a été détruit. |
| `bool IsGeneratorDestroyed(int levelNumber)` | Vrai si le générateur du niveau levelNumber (à partir de 1) a été détruit. |
| `int CompleteCurrentLevel(bool generatorDestroyed)` | À appeler quand la sortie du niveau en cours est atteinte. Retient l'état du générateur, passe au niveau suivant et renvoie les points gagnés. |
| `GameSession Restore(int currentLevelNumber, IEnumerable<int> levelsWithDestroyedGenerator)` | Recrée une partie à partir d'une sauvegarde. La partie reprendra au DÉBUT du niveau en cours. Refuse une sauvegarde incohérente. Pas encore utilisée (le jeu ne reprend pas une partie en cours). |

## Moteur de script (Source/Scripting)

### ScriptParser  (classe, `Scripting/ScriptParser.cs`)

Transforme le texte XML écrit par le joueur en une liste de commandes. Deux passes : 1. XmlReader + XSD : vérifier le script et noter la ligne de chaque commande ; 2. DOM + XPath : retrouver les commandes et lire leurs attributs.

| Membre | Rôle |
|---|---|
| `string ScriptNamespace` | Le namespace obligatoire des scripts : `http://www.example.org/script`. |
| `ScriptParser(string schemaPath)` | Charge le schéma Script.xsd utilisé pour vérifier les scripts. |
| `ScriptParseResult Parse(string scriptText)` | Vérifie le texte du joueur avec le XSD puis le lit avec DOM et XPath. Renvoie les commandes, ou la liste des erreurs avec leur ligne. |

### ScriptParseResult  (classe, `Scripting/ScriptParseResult.cs`)

Le résultat de la lecture d'un script : soit des commandes prêtes à exécuter, soit la liste des erreurs à montrer au joueur (jamais les deux).

| Membre | Rôle |
|---|---|
| `IReadOnlyList<ScriptCommand> Commands` | Les commandes du script, dans l'ordre (vide si le script est refusé). |
| `IReadOnlyList<ScriptError> Errors` | Les erreurs trouvées (vide si le script est correct). |
| `bool IsValid` | Vrai si le script ne contient aucune erreur. |
| `ScriptParseResult Success(List<ScriptCommand> commands)` | Crée un résultat réussi avec la liste des commandes. |
| `ScriptParseResult Failure(List<ScriptError> errors)` | Crée un résultat en échec avec la liste des erreurs. |

### ScriptError  (structure, `Scripting/ScriptError.cs`)

Une erreur trouvée dans le script du joueur (Line = 0 si la ligne est inconnue).

| Membre | Rôle |
|---|---|
| `ScriptError(int Line, string Message)` | constructeur et propriétés |
| `string ToString()` | Le message prêt à afficher : « Ligne n : message ». |

### ScriptRunState  (énumération, `Scripting/ScriptRunner.cs`)

Où en est l'exécution du script (ce que l'interface affiche).

Valeurs : `Ready` (rien ne tourne : niveau dans son état initial, en attente de Run), `Running` (le script s'exécute), `Stopped` (arrêté par le joueur (bouton Stop) : le niveau est figé), `LevelCompleted` (la sortie est atteinte), `PlayerDied` (le personnage est mort (la cause est dans World.DeathCause)), `ScriptEndedWithoutExit` (plus de commandes, personnage posé au sol, sortie non atteinte)

### ScriptRunner  (classe, `Scripting/ScriptRunner.cs`)

Exécute les commandes une par une, frame par frame, sur le GameWorld. C'est lui qui fait avancer le monde : à appeler une fois par frame (Update de MonoGame). Boutons de l'interface : Run -> Start(commandes) Stop -> Stop() Reset -> Reset()

| Membre | Rôle |
|---|---|
| `GameWorld World` | Le niveau sur lequel agissent les commandes. |
| `ScriptRunState State` | Où en est l'exécution du script. |
| `IReadOnlyList<ScriptCommand> Commands` | Les commandes en cours d'exécution. |
| `ScriptCommand CurrentCommand` | La commande en cours (affichée dans le panneau du jeu), ou null. |
| `bool HasResult` | Vrai quand la tentative a un résultat (réussite, mort, ou script fini sans sortie). |
| `ScriptRunner(GameWorld world)` | Crée l'exécuteur pour ce niveau. |
| `void Start(IReadOnlyList<ScriptCommand> commands)` | Bouton Run : repart TOUJOURS du début du niveau, puis lance les commandes. |
| `void Stop()` | Bouton Stop : fige le niveau dans son état actuel. |
| `void Reset()` | Bouton Reset (et après une mort) : niveau et commandes reviennent à l'état initial. |
| `void Update()` | Une frame : les commandes agissent, puis le monde avance, puis on regarde si c'est fini. |

### CommandStatus  (énumération, `Scripting/ScriptCommand.cs`)

Ce que répond une commande après avoir agi pendant une frame.

Valeurs : `Running` (pas finie : on la rappellera à la frame suivante), `Finished` (finie, et elle a utilisé cette frame : la suivante démarrera à la frame d'après), `FinishedInstantly` (finie sans prendre de temps : la suivante peut démarrer dans la même frame)

### ScriptCommand  (classe, `Scripting/ScriptCommand.cs`)

*Classe abstraite.* Une commande du script (une balise XML comme <right distance="3"/>). Elle n'agit sur le jeu qu'à travers les méthodes du GameWorld.

| Membre | Rôle |
|---|---|
| `int LineNumber` | Ligne de la balise dans le script, pour les messages et pour surligner la commande en cours. |
| `ScriptCommand(int lineNumber)` | Constructeur commun à toutes les commandes : retient la ligne de la balise. |
| `CommandStatus Step(GameWorld world)` | Appelée une fois par frame tant que c'est la commande en cours, AVANT world.Update(). |
| `void Reset()` | Remet la commande à zéro pour une nouvelle tentative (rien à faire par défaut). |

### MoveCommand  (classe, `Scripting/MoveCommand.cs`)

<left distance="n"/> et <right distance="n"/> : marcher de n cases.

| Membre | Rôle |
|---|---|
| `Direction Direction` | Sens de la marche : gauche (left) ou droite (right). |
| `int Distance` | Nombre de cases à parcourir. |
| `MoveCommand(Direction direction, int distance, int lineNumber)` | Crée la commande. Refuse une distance nulle ou négative. |
| `void Reset()` | Remet à zéro la distance restante, pour une nouvelle tentative. |
| `CommandStatus Step(GameWorld world)` | Fait un pas de marche. Finie quand la distance est parcourue ou quand un mur bloque le personnage. |
| `string ToString()` | Redonne la balise XML de la commande. |

### WaitCommand  (classe, `Scripting/WaitCommand.cs`)

<wait frames="n"/> : ne rien faire pendant n frames (60 frames = 1 seconde).

| Membre | Rôle |
|---|---|
| `int Frames` | Nombre de frames à attendre (60 frames = 1 seconde). |
| `WaitCommand(int frames, int lineNumber)` | Crée la commande. Refuse un nombre de frames nul ou négatif. |
| `void Reset()` | Remet à zéro le compte à rebours, pour une nouvelle tentative. |
| `CommandStatus Step(GameWorld world)` | Décompte une frame sans rien faire. Finie quand le compte arrive à zéro. |
| `string ToString()` | Redonne la balise XML de la commande. |

### JumpCommand  (classe, `Scripting/JumpCommand.cs`)

<jump/> : lance un saut. La commande est instantanée : la suivante démarre dans la même frame, ce qui permet <jump/> puis <right distance="2"/> pour sauter vers la droite. Sans effet si le personnage est déjà en l'air ou baissé.

| Membre | Rôle |
|---|---|
| `JumpCommand(int lineNumber)` | Crée la commande à partir de la ligne de sa balise. |
| `CommandStatus Step(GameWorld world)` | Lance un saut, puis répond FinishedInstantly : la commande suivante démarre dans la même frame. |
| `string ToString()` | Redonne la balise XML de la commande. |

### CrouchCommand  (classe, `Scripting/CrouchCommand.cs`)

<crouch/> : se baisser (instantané). Il reste baissé jusqu'à <stand/>.

| Membre | Rôle |
|---|---|
| `CrouchCommand(int lineNumber)` | Crée la commande à partir de la ligne de sa balise. |
| `CommandStatus Step(GameWorld world)` | Baisse le personnage, puis répond FinishedInstantly : la commande suivante démarre dans la même frame. |
| `string ToString()` | Redonne la balise XML de la commande. |

### StandCommand  (classe, `Scripting/StandCommand.cs`)

<stand/> : se relever (instantané). Sans effet s'il y a un plafond au-dessus.

| Membre | Rôle |
|---|---|
| `StandCommand(int lineNumber)` | Crée la commande à partir de la ligne de sa balise. |
| `CommandStatus Step(GameWorld world)` | Relève le personnage, puis répond FinishedInstantly : la commande suivante démarre dans la même frame. |
| `string ToString()` | Redonne la balise XML de la commande. |

### InteractCommand  (classe, `Scripting/InteractCommand.cs`)

<interact/> : détruire le générateur s'il est assez proche, sinon rien (instantané).

| Membre | Rôle |
|---|---|
| `InteractCommand(int lineNumber)` | Crée la commande à partir de la ligne de sa balise. |
| `CommandStatus Step(GameWorld world)` | Essaie de détruire le générateur, puis répond FinishedInstantly : la commande suivante démarre dans la même frame. |
| `string ToString()` | Redonne la balise XML de la commande. |

## Rapports (Source/Reporting)

### ReportGenerator  (classe, `Reporting/ReportGenerator.cs`)

Applique une feuille XSLT à un fichier XML et écrit le résultat dans un fichier.

| Membre | Rôle |
|---|---|
| `void Transform(string xslFile, string xmlFile, string outputFile)` | Applique la feuille XSLT xslFile au fichier xmlFile et écrit le résultat dans outputFile. |

## Chargement des niveaux (Source/Loaders)

### LevelLoader  (classe, `Loaders/LevelLoader.cs`)

Lit un niveau et son jeu de tuiles dans les fichiers XML. Chaque fichier est d'abord validé avec son schéma XSD, puis lu avec un `XmlReader`.

| Membre | Rôle |
|---|---|
| `LevelLoader(string levelSchemaPath, string tilesetSchemaPath)` | Retient les chemins de `Level.xsd` et `tileset.xsd`. Erreur si un fichier n'existe pas. |
| `(LevelData, TileSetData) Load(string levelPath)` | Valide et lit le niveau, puis le jeu de tuiles indiqué par l'attribut `tileset` du niveau. Vérifie aussi la cohérence : nombre de lignes et de colonnes, numéros de tuiles connus, objets dans les limites du niveau, patrouille de la créature correcte. Lance une `InvalidDataException` si quelque chose ne va pas. |

## Classes de données (Source/Models)

Ces classes ne contiennent que des données lues dans les fichiers XML (pas de règles du jeu). Elles sont remplies par le `LevelLoader`, puis utilisées par `GameWorld` et `TileGrid`.

| Classe | Contenu |
|---|---|
| `LevelData` | id, nom, chemin du jeu de tuiles, la carte (`TileMap`) et les objets (`Objects`). |
| `TileMapData` | largeur, hauteur, taille d'une case en pixels, liste des couches. |
| `TileLayerData` | nom de la couche et ses lignes (une liste de numéros de tuiles par ligne). |
| `LevelObjectsData` | départ du personnage, créatures, pièges, générateur, sortie. |
| `PlayerStartData` | case de départ du personnage (x, y). |
| `CreatureData` | position, taille, bornes de la patrouille, vitesse (cases par seconde), direction de départ. |
| `HazardData` | id, type (`HazardType`), position, taille. |
| `GeneratorData`, `ExitData` | id, position, taille. |
| `TileSetData` | id, nom et liste des tuiles. |
| `TileDefinition` | numéro, nom et collision d'une tuile. |
| `Direction` (énumération) | `Left`, `Right`. |
| `HazardType` (énumération) | `Electronic`. |
| `TileCollision` (énumération) | `None`, `Solid`, `Lethal`. |

## Sauvegarde des profils (Source/Saving)

Les profils sont lus et écrits avec `XmlSerializer` (sérialisation C#). Les fichiers respectent `Player.xsd` et `Players.xsd`.

### PlayerProfile  (classe, `Saving/PlayerProfile.cs`)

Le profil d'un joueur, enregistré dans `Data/Saves/Players/<nom>.xml` (élément racine `<player>`).

| Membre | Rôle |
|---|---|
| `string Namespace` | Constante : le namespace des fichiers joueurs, `http://www.example.org/player`. |
| `string Name` | Nom du joueur (attribut `name`), sert aussi de nom de fichier. |
| `DateTime Created` | Date de création du profil (attribut `created`, sans l'heure). |
| `PlayerStatistics Statistics` | Les statistiques (élément `statistics`). |
| `List<int> CompletedLevels` | *Lecture seule.* Numéros des niveaux terminés (élément `completedLevels`). |
| `List<GameRecord> Games` | *Lecture seule.* Toutes les parties (élément `games`). |
| `SavedGame SavedGame` | Une partie en cours (facultatif). Lue si elle existe, jamais écrite par le jeu. |
| `string FileName` | *Lecture seule, non sauvegardée (`[XmlIgnore]`).* Nom du fichier : `<nom>.xml`. |
| `void AddGame(GameRecord game)` | Ajoute une partie et met à jour les statistiques et les niveaux terminés. |

### PlayerStatistics, GameRecord, SavedGame  (classes, `Saving/PlayerProfile.cs`)

| Classe | Contenu |
|---|---|
| `PlayerStatistics` | `GamesPlayed`, `BestScore`, `TotalScore`, `TotalAttempts`, `TotalDeaths` (attributs de `<statistics>`). |
| `GameRecord` | une partie : `Date`, `Score`, `Result` (`GameResult`), `Ending` (`GameEnding`), `GeneratorDestroyed`, `Attempts`, `Deaths`. |
| `SavedGame` | une partie en cours : `Started`, `Level`, `Attempts`, `Script` (le texte du script). |

### GameResult  (énumération, `Saving/PlayerProfile.cs`)

Comment une partie s'est terminée. Valeurs : `Completed` (écrit `completed` : sortie atteinte), `Abandoned` (écrit `abandoned` : le joueur a quitté avant la fin).

### PlayerList, PlayerEntry  (classes, `Saving/PlayerProfile.cs`)

La liste des joueurs, `Data/Saves/players.xml` (élément racine `<players>`). `PlayerList.Players` est une liste en lecture seule de `PlayerEntry` (`Name`, `File` : chemin du fichier du joueur, par exemple `Players/Yahia.xml`).

### SaveManager  (classe statique, `Saving/SaveManager.cs`)

Lit et écrit les profils avec `XmlSerializer`.

| Membre | Rôle |
|---|---|
| `bool IsValidName(string name)` | Vrai si le nom respecte `Player.xsd` : 1 à 20 lettres, chiffres, `-` ou `_`. |
| `PlayerProfile LoadOrCreate(string savesDir, string playerName)` | Désérialise le profil du joueur s'il existe, sinon crée un profil vide (date du jour). Erreur si le nom est invalide. |
| `void Save(string savesDir, PlayerProfile profile)` | Sérialise le profil dans `Players/<nom>.xml`, puis ajoute le joueur dans `players.xml` s'il n'y est pas. |
| `string ProfilePath(string savesDir, string playerName)` | Chemin du fichier d'un joueur. |

## Programmes annexes (Tools)

Ce sont des programmes console, sans MonoGame. On les lance depuis le dossier `Scriptformer`.

| Programme | Fichier | Rôle |
|---|---|---|
| `ConsoleTests` | `Tools/ConsoleTests/Program.cs` | Programme sans graphiques : charge le vrai niveau, fait bouger le personnage, teste la créature, le générateur, le moteur de script, le score et une partie complète. Teste aussi la sauvegarde (lecture d'un profil, écriture puis relecture, validation avec `Player.xsd`, partie finie et partie abandonnée). Affiche OK ou ERREUR pour chacun des 35 tests. |
| `XmlValidator` | `Tools/XmlValidator/Program.cs` | Vérifie tous les schémas, puis valide chaque fichier XML de `Data` avec le schéma qui a le même namespace. |
| `ReportBuilder` | `Tools/ReportBuilder/Program.cs` | Applique les trois feuilles XSLT : `games.xml`, la page des meilleurs scores et une page HTML par joueur. La liste des joueurs est lue dans `players.xml` avec DOM + XPath. |
