# Whack-a-Mole VR • Bilan de livraison

Branche vérifiée avant et après le travail avec git branch --show-current, **hanaa-game**. État initial propre. Aucun commit, push, changement de branche, import depuis une autre branche ou merge. La seule modification d'un fichier préexistant est l'ajout de la scène en cinquième position dans les Build Settings. Aucun changement du hub, des autres jeux ou des dépendances du dépôt.

## Scène et contrôles

Ouvrir Assets/ArcadeVR/WhackAMole/Scenes/WhackAMole.unity dans Unity 2022.3.62f3. Sélectionner WHACK-A-MOLE VR pour régler les dix entrées Stages et le décalage de hauteur Drop. La salle et le tableau apparaissent en Play Mode. Dans Game, cliquer sur PLAY puis sur les taupes. Échap suspend et reprend. F6 active ou désactive XR Device Simulator. Sur Quest, les commandes prévues sont le rayon de la main droite, la gâchette pour sélectionner et frapper, et B pour la pause. Les frappes sont à distance, sans déplacement nécessaire.

Le namespace ArcadeVR.WhackAMole isole la logique du jeu. ArcadeRoom crée la salle, la table, les neuf trous et le maillet. MoleView anime les modèles et les particules. MoleRound gère les règles, le tirage sans superposition, les transitions et la pause. MoleInput et MoleGloves gèrent la visée, les mains et les commandes. MolePanel dessine les scores, les cœurs et les menus. Synth génère la musique et les effets. WhackAMoleGameManager relie ces composants et enregistre le meilleur score. Le dossier Editor contient le test. Les ressources générées en mémoire ne sont pas des prefabs ou des clips éditables hors Play Mode.

## Règles

Les objectifs vont de 20 à 155 par pas de 15. Les durées sont de 3, 2,5, 2, 1,5, 1,2, 1, 0,8, 0,7, 0,6 et 0,5 seconde. Les limites simultanées sont de 1, 2, 2, 3, 3, 4, 4, 5, 5 et 5. La probabilité dorée choisie est de 14 %, la rouge passe de 8 % à 30,5 %. Les intervalles et probabilités sont réglables. Les taupes brunes valent 1 point et les dorées 5. Une rouge coûte une des cinq vies et confère deux secondes de protection. Aucun point perdu, aucune pénalité sur raté. Chaque niveau conserve les vies et le total. Après le dixième, VICTORY affiche le total. À zéro vie, GAME OVER. RESTART repart au niveau 1.

## Validation

Tests réels en Play Mode sur une copie temporaire des sources avec la dépendance Unity MCP déjà en cache. Le projet original était ouvert dans Unity. Les scripts, shaders, scène et couverture testés ont été comparés par empreinte aux fichiers livrés. Compilation Unity réussie, 47 contrôles Whack validés, sortie 0, sans exception au dernier passage. Les résultats sont dans [PlayMode.txt](PlayMode.txt).

- Souris virtuelle Input System pour HOW TO PLAY, retour de l'aide, PLAY, PAUSE, RESUME et frappe dorée. Vérification du gel, des neuf emplacements visibles et du refus d'une deuxième frappe. Échap et F6 ont été simulés au clavier. RESTART et retour final ont été déclenchés via les événements des boutons. Le chargement réel d'ArcadeHub a été constaté.
- Le test force certaines couleurs et accélère le temps de jeu pour la protection, la perte des cinq vies, les plafonds d'apparition, les dix objectifs, la victoire à 875 points et la lecture du record PlayerPrefs. Il restaure la préférence précédente. La persistance après redémarrage complet reste à contrôler.
- [Menu](WhackMenu.png) et [arène](WhackArena.png) capturés dans Unity. La capture de l'arène force les trois variantes au niveau 1 pour les comparer. En partie normale le premier niveau n'affiche qu'une taupe.
- Tests de règles et parcours souris Color Run réussis, dont le passage au niveau 2. Ils ont été exécutés avant les derniers ajustements locaux de présentation et du test clavier de Whack-a-Mole.
- XR Interaction Toolkit 2.6.5, actions UI, rayon droit, EventSystem, XR UI Input Module et raycaster vérifiés. Le simulateur démarre et s'arrête. Son interface et celle du hub ont besoin d'un clavier en mode batch. La dernière exécution fournit une souris et un clavier virtuels. Configuration Android contrôlée sur fichiers, SDK minimum 29, ARM64, initialisation XR et chargeur Oculus. Module Android installé. Aucun APK construit. Aucun casque physique accessible pour valider B, les vibrations, le confort, le rendu stéréo ou la fluidité. Les tests automatisés ne valident pas la perception du son.
- Pour relancer le parcours PC, utiliser Tools → ArcadeVR → Test Whack-a-Mole PC. Les vérifications clavier, les captures et la sortie vers le hub sont réservées au mode batch.

## Intégration ultérieure

Voir le [guide du module](../../../Assets/ArcadeVR/WhackAMole/README.md). À l'intégration des quatre cartes, lier WHACK-A-MOLE VR à ArcadeVR.WhackAMole.WhackAMoleGameManager.Launch() et utiliser Textures/WhackAMoleCover.png. Conserver le chargement Single et vérifier ColorRun, absente des Build Settings initiaux. Tester les quatre allers-retours. L'interface actuelle d'ArcadeHub reste inchangée.

## Inventaire exact de GitHub Desktop

M désigne le fichier modifié. Les lignes ?? désignent les nouveaux fichiers non indexés.

```text
 M ProjectSettings/EditorBuildSettings.asset
?? Assets/ArcadeVR/WhackAMole.meta
?? Assets/ArcadeVR/WhackAMole/Animations.meta
?? Assets/ArcadeVR/WhackAMole/Animations/.gitkeep
?? Assets/ArcadeVR/WhackAMole/Audio.meta
?? Assets/ArcadeVR/WhackAMole/Audio/.gitkeep
?? Assets/ArcadeVR/WhackAMole/Editor.meta
?? Assets/ArcadeVR/WhackAMole/Editor/WhackPlayCheck.cs
?? Assets/ArcadeVR/WhackAMole/Editor/WhackPlayCheck.cs.meta
?? Assets/ArcadeVR/WhackAMole/Materials.meta
?? Assets/ArcadeVR/WhackAMole/Materials/Candy.shader
?? Assets/ArcadeVR/WhackAMole/Materials/Candy.shader.meta
?? Assets/ArcadeVR/WhackAMole/Materials/MoleGlove.shader
?? Assets/ArcadeVR/WhackAMole/Materials/MoleGlove.shader.meta
?? Assets/ArcadeVR/WhackAMole/Models.meta
?? Assets/ArcadeVR/WhackAMole/Models/.gitkeep
?? Assets/ArcadeVR/WhackAMole/Prefabs.meta
?? Assets/ArcadeVR/WhackAMole/Prefabs/.gitkeep
?? Assets/ArcadeVR/WhackAMole/README.md
?? Assets/ArcadeVR/WhackAMole/README.md.meta
?? Assets/ArcadeVR/WhackAMole/Scenes.meta
?? Assets/ArcadeVR/WhackAMole/Scenes/WhackAMole.unity
?? Assets/ArcadeVR/WhackAMole/Scenes/WhackAMole.unity.meta
?? Assets/ArcadeVR/WhackAMole/Scripts.meta
?? Assets/ArcadeVR/WhackAMole/Scripts/ArcadeRoom.cs
?? Assets/ArcadeVR/WhackAMole/Scripts/ArcadeRoom.cs.meta
?? Assets/ArcadeVR/WhackAMole/Scripts/MoleGloves.cs
?? Assets/ArcadeVR/WhackAMole/Scripts/MoleGloves.cs.meta
?? Assets/ArcadeVR/WhackAMole/Scripts/MoleInput.cs
?? Assets/ArcadeVR/WhackAMole/Scripts/MoleInput.cs.meta
?? Assets/ArcadeVR/WhackAMole/Scripts/MolePanel.cs
?? Assets/ArcadeVR/WhackAMole/Scripts/MolePanel.cs.meta
?? Assets/ArcadeVR/WhackAMole/Scripts/MoleRound.cs
?? Assets/ArcadeVR/WhackAMole/Scripts/MoleRound.cs.meta
?? Assets/ArcadeVR/WhackAMole/Scripts/MoleView.cs
?? Assets/ArcadeVR/WhackAMole/Scripts/MoleView.cs.meta
?? Assets/ArcadeVR/WhackAMole/Scripts/Synth.cs
?? Assets/ArcadeVR/WhackAMole/Scripts/Synth.cs.meta
?? Assets/ArcadeVR/WhackAMole/Scripts/WhackAMoleGameManager.cs
?? Assets/ArcadeVR/WhackAMole/Scripts/WhackAMoleGameManager.cs.meta
?? Assets/ArcadeVR/WhackAMole/Textures.meta
?? Assets/ArcadeVR/WhackAMole/Textures/WhackAMoleCover.png
?? Assets/ArcadeVR/WhackAMole/Textures/WhackAMoleCover.png.meta
?? Assets/ArcadeVR/WhackAMole/UI.meta
?? Assets/ArcadeVR/WhackAMole/UI/.gitkeep
?? Reports/ArcadeVR/WhackAMole/PlayMode.txt
?? Reports/ArcadeVR/WhackAMole/Rapport.md
?? Reports/ArcadeVR/WhackAMole/WhackArena.png
?? Reports/ArcadeVR/WhackAMole/WhackMenu.png
```
