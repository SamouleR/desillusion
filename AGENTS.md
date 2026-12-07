# AGENTS.md : consignes pour les agents IA (Codex, Claude...)

Projet DÉSILLUSION : escape game VR en 4 salles (BUT MMI3, IUT de Vélizy). Une salle par membre de l'équipe.
Ce fichier sert surtout à la salle 3 (Jan) : crypte vampire, Nouvelle-Angleterre 1892, épidémie de tuberculose (affaire Mercy Brown).
Réponds en français. Style simple : c'est un projet d'étudiant.

## Stack
- Unity 6000.3.30f1, URP, XR Interaction Toolkit 3.5.1, OpenXR, cible Meta Quest 3 en autonome (Android).
- Projet Unity dans `Unity/`. Régie (serveur Node pour projecteurs et son) dans `Regie/`.
- Sources lourdes (.blend, .psd, WAV, rushes) sur Google Drive, pas dans Git LFS (quota limité).

## Règles Git (à respecter)
- Jan travaille sur la branche `salle3-vampire`. On passe par une pull request vers `main`, jamais de push direct sur main.
- Avant chaque commit : `git checkout -- Unity/Assets/XR/Settings/OpenXRPackageSettings.asset` (Unity le modifie tout seul, il ne faut pas le committer).
- Ne touche qu'à `Unity/Assets/Salle3_Vampire/`. Les dossiers des autres salles ne sont pas à toi.
- Fichiers communs à toute l'équipe : `Unity/Assets/_Commun/`, les réglages URP / qualité, `ProjectSettings/`, `Regie/`. Ne les modifie pas sans le dire clairement à Jan (les autres salles en dépendent).
- `Unity/Captures/` et `Unity/Commandes/` sont ignorés par Git.

## Point le plus important : la scène est GÉNÉRÉE par code
La scène `Salle3_Vampire/Scenes/Salle3_Vampire.unity` est reconstruite par des scripts éditeur.
Une modification faite à la main dans la scène (ou dans son YAML) est écrasée à la prochaine génération.
=> On modifie les scripts de `Salle3_Vampire/Editor/`, puis on relance le menu :
`Désillusion/Salle 3 : générer la greybox de la crypte`

Ordre de génération (`GreyboxCrypte.cs`) :
1. murs, sol, plafond, mobilier de base, gameplay (indices, loupe, microscope, carte, aide, intro)
2. `TorcheEtSupports.Creer` : torche Sketchfab + 4 supports muraux (sockets)
3. `HabillageCrypte.Appliquer` : textures, brume, obscurité, neige
4. `ModelesSketchfab.Appliquer` : pose des modèles Sketchfab (loupe, registre, thermomètre...)
5. `DecorSalle3.Appliquer` : croix encastrée, toiles d'araignée, appelle `FenetreSalle3.Creer`
6. `CercueilSalle3.Appliquer` : cercueil ouvert procédural + couvercle (sans croix)

## Piloter Unity sans prendre l'écran (pilote à distance)
`Editor/PiloteDistance.cs` lit `Unity/Commandes/commande.txt` toutes les ~1,5 s (Unity doit être ouvert, il peut être réduit).
Une commande par ligne :
- `refresh` : réimporte et recompile (attendre ~60 s avant la commande suivante)
- `menu <chemin exact du menu>` : ex. `menu Désillusion/Salle 3 : générer la greybox de la crypte`
- `play` / `stop`
Le résultat et les erreurs/warnings de la console arrivent dans `Unity/Commandes/resultat.txt`.
Toujours vérifier `resultat.txt` après une génération et après un play (aucune erreur attendue).

Menus utiles :
- `Désillusion/Salle 3 : générer la greybox de la crypte`
- `Désillusion/Salle 3 : captures pour le dossier` (PNG dans `Unity/Captures/Dossier`)
- `Désillusion/Salle 3 : photos des modèles (vérification)`
- `Désillusion/Salle 3 : photos des pièces d'un modèle (vérification)` (FBX nommé dans `Commandes/pieces.txt`)
- `Désillusion/Salle 3 : recréer la police ancienne`
Pour vérifier un rendu, fais des captures et regarde les images : ne pas deviner l'orientation d'un modèle.

## Scripts de jeu (`Salle3_Vampire/Scripts`)
- `Loupe.cs` / `IndiceLoupe.cs` : loupe à render texture. Les détails cachés sont sur le layer "Loupe" (8), invisibles à l'œil nu, visibles dans la loupe.
- `IndiceObjet.cs`, `VueMicroscope.cs`, `LameMicroscope.cs`, `MoletteMiseAuPoint.cs`, `SocketMicroscope.cs` : microscope (lame de crachat, bacille).
- `Parchemin.cs` : tous les textes du jeu (parchemin + TMP, police IM Fell English dans `Resources/Polices`, effet machine à écrire). `TexteDevantJoueur.cs` le place devant le joueur.
- `AideSalle3.cs` : aide en 3 niveaux (lueur, texte vague, texte clair), bouton B/Y ou touche H, délais 60/120/180 s.
- `ArriveeSalle3.cs` : fondu depuis le noir + 3 phrases d'intro.
- `TorcheFlamme.cs` (scintillement), `SocketTorche.cs` (n'accepte que la torche), `PriseCollante.cs` (prise collante : un appui pour prendre, un appui pour lâcher, uniquement sur la torche).
- `CarteExplication.cs`, `SocketCarte.cs`, `RevelationCrypte.cs`, `EnqueteCorps.cs`, `EnqueteCrypte.cs`, `IllusionCrypte.cs` : progression de l'enquête et révélation finale.
- `LibererApresPrise.cs`, `BalancementLanterne.cs` : anciens, plus utilisés par la torche.
- Communs : `_Commun/Scripts/Carnet.cs`, `LiaisonRegie.cs` (UDP 9050/9051/9052 vers la régie), `Salle.cs`, `PortailSalle.cs`.

## Contraintes techniques connues
- Quest : pas d'ombres pour les lumières additionnelles. Garder peu de lumières (limite 4 par objet dans le preset Android "Standalone Performant").
- Le joueur n'a PAS de lumière : on y voit avec la torche, les bougies, la lune par la fenêtre. Ne pas éclaircir l'ambiance globale sans accord.
- Textures en 1024 max. Normal maps Unreal : canal vert à inverser.
- Modèles Sketchfab : uniquement CC-BY ou CC0 (vérifier sur `api.sketchfab.com/v3/models/{uid}`, champ licence). "Standard" et "Editorial" = payant, interdit. Chaque modèle ajouté va dans `Modeles/Sketchfab/CREDITS.txt`.
- Modèles et textures procédurales générés par les scripts éditeur, rangés dans `Salle3_Vampire/Modeles/`.

## État actuel (7 déc. 2026)
Fait : obscurité, torche Sketchfab avec supports, textes sur parchemin, loupe, microscope (mécanique), aide, intro, décor (croix encastrée, toiles), vraie fenêtre avec nuit dehors et rayon de lune sur le cercueil, cercueil ouvert procédural.
Pas encore committé au moment d'écrire ce fichier : fenêtre / cercueil / croix (à committer par Jan).

Reste à faire, dans l'ordre prévu :
1. La morte dans le cercueil : modèle "Victorian Woman dress" (Sketchfab, CC-BY, uid 36195b0dbc59401aab9c30439055eded), couchée dans le cercueil (fond intérieur vers y ≈ 0.525, tête vers -X), remplacer "Corps sous drap", puis recaler les zones d'indices loupe (bouche, ventre, mains).
2. Le drap (Blanket, CC-BY, uid 913519ccf84c45fd8235a5e72e478915).
3. Microscope Sketchfab d'époque (`old-microscope.zip` dans les Téléchargements de Jan) en gardant molette et oculaire.
4. Petits objets : pile de livres, flacon d'apothicaire, encrier, crâne, bougeoir, sacoche de médecin (à décimer). Bibliothèque plus tard (titres choisis par Jan).
5. Lettres / papiers et plaque commémorative (à faire soi-même).
6. L'esprit : 1 ou 2 apparitions scénarisées, bien faites (pas une ellipse).
7. Refaire le tableau à cartes.
8. Voix ElevenLabs.
9. Test au casque.
Ménage : supprimer les modèles inutilisés (`Fenetre` gothique, `Lanterne`) et mettre à jour les crédits ; trouver d'où viennent les fines lignes blanches dans la scène.

## Façon de travailler avec Jan
- Il veut des réponses courtes, franches, et qu'on lui dise ce qui ne marchera pas.
- Avant un gros changement, explique ce que tu vas faire. Après, donne les commandes git à lancer (il commit lui-même).
- Montre-lui des captures quand le rendu change.
