# Salle 1 — extension forestière et grotte scannée

Les nouveaux modèles sont classés dans `Modeles/NouveauxScans` : `Arbres`, `Herbes`,
`Roches`, `Falaise`, `Sentier`, `Grottes`, `Racines`, `Accessoires`, `Animaux` et leurs
textures respectives. Les modèles lourds ont été réduits dans Blender avant l'import
Unity. Les textures de la forêt et des reliefs sont limitées à 2048 px ; les 28 tuiles
de la grotte Treak sont limitées à 1024 px. Les fichiers sources restent dans `Tools/scan_work`.

À l'ouverture de la scène, l'installateur ajoute automatiquement les groupes :

| Groupe | Emploi dans le niveau |
| --- | --- |
| `12 - Arbres et végétation scannés` | Pins, bouleaux, chêne, ronces et touffes d'herbe sur les côtés du sentier |
| `13 - Roches et blocs moussus scannés` | Éboulis et blocs isolés |
| `14 - Falaises et cavités photographiées` | Reliefs latéraux et arrière-plans autour de la grotte |
| `15 - Blocs et corniches Free Rocks` | Petits rochers et corniches de l'entrée |
| `16 - Faune vivante de la vallée` | Mammouth, deux cerfs, sanglier, renne et oiseaux, dans des habitats séparés |
| `17 - Apparitions du cauchemar` | Raptor et tyrannosaure visibles uniquement après l'allumage du feu |
| `18 - Racines et outils de pierre` | Racines sur les côtés, lance dans la chambre |

Le crâne d'aurochs scanné a été réduit à 16 000 faces et placé dans la chambre.
Le nouvel arbre léger sert seulement au fond de la vallée. Les assets ont été ajoutés
au projet avec leurs textures dans `Modeles/NouveauxScans`.

Le survol d'ouverture sur ordinateur dure 15 secondes : vallée, sous-bois, falaise,
entrée de la grotte puis fondu vers le réveil. En casque VR, la caméra suit le casque
pour éviter un déplacement forcé. Le sentier central conserve une largeur de 3 m.
Le réveil comprend deux clignements en amande, puis une ouverture complète. Sur écran,
le point de vue remonte depuis une position basse et s'oriente graduellement ; dans un
casque, la tête reste suivie et seules les paupières se déplacent.

L'installateur `Editor/PrehistoireAutoSceneRepair.cs` ouvre la vraie scène en mode
additif, l'enrichit et la sauvegarde, même si Unity avait restauré une scène temporaire.
On peut aussi lancer `Désillusion > Salle 1 > Appliquer les assets et sauvegarder la vraie
scène` lorsque l'éditeur a terminé l'import. Les groupes `12` à `18` doivent être
visibles dans la hiérarchie après ouverture de `Scenes/Salle1_Prehistoire.unity`.

Le pack `Free Rocks` et `3D Modern Menu UI` se trouvent sous `Assets_Tiers`,
respectivement dans `Environnements/Free_Rocks` et `UI/SlimUI`. Le pack de menu est
importé avec ses prefabs, animations, polices et scripts ; sa scène démo n'est pas
utilisée par le niveau. Il reste à faire la validation visuelle dans Unity, les mesures
de cadence sur Quest 3, puis les réglages de taille et d'occlusion selon le casque.

Les modèles de dinosaures fournis proviennent d'une extraction du jeu *Jurassic Park*
d'après la page Sketchfab du raptor. Ils servent ici au prototype local de cauchemar ;
leur réutilisation et leur distribution devront être vérifiées avant toute diffusion.

## Recherche Sketchfab complémentaire

- Bison animé et téléchargeable, 61 100 triangles, CC Attribution :
  https://sketchfab.com/3d-models/animated-free-bison-be2dcd97db1c4b9c91a7728d9bc89925
- Mammouth animé léger (repos, marche, tête), 518 triangles, CC Attribution :
  https://sketchfab.com/3d-models/low-poly-mammoth-41cec47f5a354e15b8ea8d82e0e3a2fd

Ces deux références ne sont pas incluses dans le projet : les modèles fournis localement
ont déjà été intégrés. Un modèle Sketchfab supplémentaire nécessite encore son fichier
source et la vérification de sa licence avant installation.

## Suite de la construction

### Nouvelle chambre du rituel

Le groupe `22 - Interieur naturel et quete du feu` remplace visuellement la
chambre modulaire reguliere. Il comporte six sous-groupes : sol et chemin,
parois et alcoves, voute, roches moussues, racines et accessoires, lumiere froide.
Le sol praticable est continu. Les anciennes parois et les anciens scans de la
chambre sont desactives pour eviter les doubles surfaces, tandis que le foyer,
les objets interactifs et le portail de la scene sont conserves.

Les parois alternent les modules de grotte du pack Mines and Cave Set avec les
scans de paroi moussue. L'alcove ouest emploie le scan Treak ; trente-deux
pierres humides et six ensembles de racines sont repartis sur les bords.
Un tronc fossilise, des buches, une torche et un crane d'aurochs completent
la mise en scene. La pyrite, le silex et le fagot restent chacun sur leur
station de collecte distincte. La lumiere bleue permet la lecture de la
chambre avant que le feu ne cree les reflets chauds des parois.

La scene a ete sauvegardee par Unity apres la reconstruction. Le cadrage exact,
la lisibilite des textures et la cadence sur Quest 3 demandent encore une
verification en vue Jeu et en casque.

La scene enregistree contient les groupes `19 - Grotte reconstruite - seuil, passage et foyer`
et `20 - Scans textures de la grotte` : arche asymetrique, couloir rocheux, alcoves,
parois moussues et racines. Le foyer reste eteint avant le rituel ; ses reflets sur
les parois suivent ensuite la lumiere du feu. La ressource preparee sur le foyer est
recalee sur son support pour eviter un double decalage lors de la pose.

Le paysage sonore ajoute un souffle profond dans la grotte et un ruisseau situe en
contrebas, a gauche du sentier. Les niveaux de ces pistes changent progressivement
quand le joueur franchit l'entree. Les nouveaux clips viennent du pack audio deja
importe. Le test visuel dans Unity et le test en casque restent a faire.

## Joueur VR Quest 3

L'installateur place le prefab `XR Origin (XR Rig)` fourni par les Starter Assets XRI
dans la scene sous `Joueur VR - Quest 3`. Sur ordinateur sans casque, ce rig se
masque avant l'apparition de la camera desktop. Sur Quest, il conserve la camera
suivie, les manettes et la locomotion du prefab. Pendant le reveil, les composants
de deplacement sont suspendus puis reactives quand les yeux sont ouverts.

La gachette de chaque manette peut ramasser la pyrite, le silex et le fagot, preparer
le foyer, puis toucher les trois pierres du rituel. Les objets proches de la main
sont prioritaires ; un rayon permet aussi d'interagir jusqu'a 3,2 m. Le parcours
desktop reste accessible au clavier et a la souris.

Ces changements sont dans les scripts et sont appliques a la scene par
`PrehistoireAutoSceneRepair` a la prochaine ouverture de l'editeur. La validation
en casque et le test Play doivent etre faits avant une livraison jouable.

Le prefab XRI utilise aussi un chargement de secours dans `Resources/Prehistoire` :
si la scene n'a pas encore ete sauvegardee avec `Joueur VR - Quest 3`, le mode
Quest peut creer ce rig au demarrage du jeu. Lorsque l'instance sera presente dans
la scene, le secours ne dupliquera pas le joueur. Le test Play du 9 decembre
s'est arrete avant chargement : client de licence Unity inaccessible, code 199.

## Inventaire de scene, 9 decembre

La scene enregistree reference maintenant les 44 FBX du dossier Salle 1 : les 34
scans et animaux de `Modeles/NouveauxScans`, les huit modeles de `FBX_Export`,
la grotte Sketchfab de remplacement et le modele de torche. Les oiseaux et le
renne sont dans la vallee, un second mammouth est proche de l'approche, et le
raptor et le tyrannosaure attendent dans le groupe 17, desactive avant le rituel.
Le gros environnement de grotte est utilise comme relief lateral, loin du couloir.
Les groupes 17 et 21 se trouvent sous la racine du decor de Salle 1.

Les FBX de l'oiseau, du raptor et du tyrannosaure contiennent des actions de squelette.
L'installateur Unity leur attribue leurs textures URP, genere les controleurs
Animator et sauvegarde les composants de mouvement lors de la prochaine ouverture
de la scene. La scene contient deja les instances des modeles, mais il faut encore
une validation visuelle dans Unity et une verification Quest 3 avant de qualifier
les animations et les textures de terminees.

Les packs de demonstration UI et les prefabs redondants ne sont pas disperses dans
le monde 3D : ils restent disponibles sous `Assets_Tiers` pour le menu et les
variantes de decor. L'ensemble des modeles FBX fournis pour la salle est reference
par le fichier de scene.
