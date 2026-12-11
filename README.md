# Désillusion — « De l'ombre à la lumière »

Escape game en réalité virtuelle (BUT MMI3, IUT de Vélizy). 4 salles, une époque par salle.

## Installer le projet
1. Unity Hub : **Unity 6000.3.30f1 (6.3 LTS)** avec *Android Build Support*, *OpenJDK* et *Android SDK & NDK Tools*. Pas besoin de Visual Studio (VS Code + extension Unity suffit).
2. Git LFS : `git lfs install` (une seule fois).
3. `git clone https://github.com/desillusion-mmi/desillusion.git`
4. Unity Hub > Ajouter > dossier `desillusion/Unity`.
5. Tester sans casque : ouvrir une scène de salle et lancer Play (le simulateur XR apparaît, aide des touches à l'écran). F5 = terminer la salle (test).

## Organisation
```
Unity/Assets/
  _Commun/            joueur, portail, carnet, scripts partagés (Jan) → modifs par pull request
  Salle1_Prehistoire/ Samuel
  Salle2_Japon/       Jayson
  Salle3_Vampire/     Jan
  Salle4_Futur/       Ilan
```
Chaque salle a sa scène dans `SalleX/Scenes/`. On ne modifie **que son dossier et sa scène**.

## Règles Git
- **À faire une fois sur chaque PC** (dans le dossier du dépôt) : `git config core.hooksPath .githooks`. Ensuite, un `git push` vers `main` est refusé : on pousse sa branche et on ouvre une pull request. Si quelqu'un pousse quand même sur `main`, l'action GitHub « Garde de main » échoue et ouvre une issue pour prévenir l'équipe (GitHub ne bloque pas le push sur un dépôt privé en offre gratuite).
- Une branche par personne (`salle1-prehistoire`, `salle3-vampire`…), jamais de travail direct sur `main`.
- Pull request vers `main` pour fusionner. On ne touche jamais à la scène d'un autre (les scènes fusionnent mal).
- Sources lourdes (.blend, .psd, WAV de travail, rushes) sur le Google Drive. Dans Unity : seulement les exports (.fbx, .png, .wav/.ogg finaux).
- Quota Git LFS limité (10 Go/mois en téléchargement pour toute l'équipe) : pas de textures 8K ni de vidéos inutiles.

## Fin de salle
Quand l'énigme est résolue, appeler `FindFirstObjectByType<Salle>().Terminer()` (ou lier `Salle.Terminer` à un UnityEvent) : la découverte va dans le carnet et le portail s'ouvre. Le joueur marche dans le cercle pour passer à la salle suivante.
