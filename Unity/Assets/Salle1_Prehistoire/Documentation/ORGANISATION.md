# Salle 1 — Préhistoire

La scène de jeu est `Scenes/Salle1_Prehistoire.unity`.

| Dossier | Contenu |
| --- | --- |
| `Scripts` | Gameplay, ambiance, sons et effets à l'exécution |
| `Editor` | Installation et habillage de la scène, test de parcours |
| `Modeles` | FBX, GLB et source de la grotte Sketchfab |
| `Textures` | Images des modèles convertis |
| `Materiaux` | Matériaux URP de la salle et des packs convertis |
| `Prefabs/Torche` | Modèle et textures de la torche |
| `Sons` | Emplacement des sons propres à la salle |
| `Assets_Tiers/Environnements` | Packs Skog et MinesAndCaveSet |
| `Assets_Tiers/Audio` | Pack Nature Essentials, dont les ambiances utilisées |
| `Assets_Tiers/Creatures` | Silhouettes du pack OlegWER |
| `Assets_Tiers/Accessoires` | Pack RetroStyleGames |
| `Assets_Tiers/VFX` | Packs feu, poussière et météo |
| `Outils` | Scripts de conversion et réparation des sources |
| `Archives/Sources` | Archive source des modèles FBX et textures |
| `Documentation/Logs` | Journaux des précédentes tentatives Unity |

Les packs ont été **déplacés avec leurs fichiers `.meta`** afin de conserver leurs GUID et les références dans les scènes et prefabs. Les installateurs de la salle 1 pointent sur leurs nouveaux chemins. À la prochaine ouverture dans Unity, laisser l'importation terminer avant de lancer `Salle1_Prehistoire`.

La sauvegarde antérieure à ces travaux reste hors de `Assets`, dans `Tools/RestorePrehistoire_20261208`, pour éviter d'importer des GUID en double.

## Trois vues de la salle

La scène ajoute le groupe `08 - Cadrages de référence` avec trois repères sans caméra active :

| Repère | Éléments de scène à cadrer |
| --- | --- |
| `01 - Approche dans la vallée` | Sol prolongé, arbres, rochers latéraux, sentier et falaise |
| `02 - Sous l'arche` | Entrée large, strates superposées, tronc fossilisé et passage libre |
| `03 - Chambre avant le feu` | Piliers, roches du foyer, objets du rituel et peintures pariétales |

Les images de référence générées montrent la direction visuelle souhaitée. Le rendu réel doit être contrôlé dans Unity après l'importation des assets. Les peintures de la chambre sont construites au lancement par `Scripts/PrehistoireMural.cs` ; elles ne sont donc visibles qu'en mode Play.

## Parcours dans la Vallée des Arches

1. Le survol sur ordinateur se termine au réveil sur le sentier de la forêt. En VR, le réveil se fait sur place avec la caméra suivie.
2. Suivre le ruisseau. La pyrite repose sur une dalle au bord du sentier. Le fagot se trouve près du seuil de la grotte.
3. Récupérer la pointe de silex dans la chambre, puis déposer les trois ressources au foyer.
4. Reproduire soleil, flamme, soleil, cendre sur les pierres du rituel. Au clavier, utiliser 1, 2, 1, 3.
5. Le feu déclenche le cauchemar, après lequel le portail existant vers le Japon s’ouvre.

Les ressources se ramassent par proximité ou au clic. Sur ordinateur, les déplacements acceptent ZQSD et WASD. Maj permet de courir.

## Décor importé

La scène référence le prefab `ValleeDesArches/ValleeDesArches.prefab`. Le terrain et le passage utilisent les collisions des maillages importés. Les arbres partagent leurs maillages, le vent est calculé dans le matériau et les petites plantes s’affichent à proximité. Les textures DCC sont réduites à 1024 px pour l’import Unity. Les échelles du décor sont adaptées au foyer et à la chambre de la scène de jeu.

Le groupe « Vallée des Arches - assets Unity » contient des prefabs Skog, Free Rocks et RetroStyleGames, les stations de collecte et la faune extérieure. Le T. rex reprend quatre clips de la source Blender dans Unity. Les 147 pistes sont conservées dans le fichier Blender.

Pour actualiser le décor, lancer `Tools/export_vallee_unity.py` dans le fichier Blender de la forêt puis utiliser « Désillusion / Salle 1 / Importer la Vallée des Arches ». Le test Unity est `PrehistoirePlaySmokeTest.Run`.

Crédit des pins et d’une partie du bois mort. [Pine Forest at Sunset — Jagobo / Florasynth, CC BY](https://sketchfab.com/3d-models/pine-forest-at-sunset-bef89be6b189456095db79107045d726)

Crédit de la paroi rupestre. [Mas d’en Ramon Bessó — Giravolt](https://sketchfab.com/3d-models/mas-den-ramon-besso-pintures-rupestres-9c8bfac5c7c3482c83529065a6123a6d)
