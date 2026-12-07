# Régie Désillusion (premier jet)

Petit serveur qui tourne sur le PC de la salle. Il :
- reçoit les messages du casque (salle en cours, découvertes du carnet, signe de vie) ;
- affiche les images du mapping sur les 2 projecteurs (une page web plein écran par projecteur) ;
- joue le son d'ambiance de chaque salle sur les enceintes ;
- déroule l'accueil (cercle au sol qui clignote 3 fois, projecteur 1, projecteur 2, plafond) ;
- envoie au casque le reset entre deux visiteurs.

## Lancer

Il faut Node.js (version 18 ou plus).

```
cd Regie
npm install
npm start
```

Puis ouvrir dans Chrome :
- la régie : http://localhost:8080
- projecteur 1 : http://localhost:8080/projecteur.html?n=1 (à mettre sur l'écran du projecteur, clic = plein écran)
- projecteur 2 : http://localhost:8080/projecteur.html?n=2

Sur la page régie, cliquer une fois sur « Activer le son » (les navigateurs bloquent le son sans clic).

Au premier lancement, Windows demande d'autoriser Node.js sur le réseau : cocher **réseaux privés**.

## Tester sans casque

Lancer la régie, puis lancer le jeu dans Unity (Play) sur le même PC : le casque simulé se connecte tout seul
(pastille verte « Casque connecté »). Changer de salle ou trouver un indice apparaît dans le journal.

## Réseau (à vérifier à l'IUT)

Ports UDP utilisés : 9050 (casque vers PC), 9051 (annonce du PC), 9052 (PC vers casque).
Le casque trouve le PC tout seul, mais **beaucoup de Wi-Fi d'école isolent les appareils entre eux** :
dans ce cas rien ne passe. Solution prévue : un petit routeur Wi-Fi ou le partage de connexion du PC, rien que pour la salle.
Si la détection automatique échoue, remplir « ipRegie » sur l'objet « Liaison régie » (adresse affichée au lancement du serveur).

## Ce qui n'est pas encore piloté

L'éclairage du plafond : la régie affiche juste un rappel pour l'allumer à la main.
On le branchera quand on saura quel matériel l'IUT prête (prise connectée, DMX...).
