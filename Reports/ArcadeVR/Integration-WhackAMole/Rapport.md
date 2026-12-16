# ArcadeHub • Remplacement du troisième jeu

Branche de travail vérifiée avant et après intervention, **integration-arcade**. État initial propre au commit 5c8a3e6. Le dossier ColorRun et son fichier .meta restent récupérables dans ce commit. Je n'ai exécuté aucun commit, push, merge, changement de branche ou ajout à l'index. Un commit externe 4528357 est apparu pendant l’intervention. Il ajoute les 44 fichiers du module et descend directement de 5c8a3e6. Le reste du remplacement est local.

## Résultat

[Menu capturé en Play Mode](ArcadeHub.png) · [Partie lancée depuis le hub](WhackAMole.png) · [Résultats des contrôles](PlayMode.txt)

Trois cartes, dans l'ordre MAZE VR, FRUIT NINJA VR et WHACK-A-MOLE VR. La troisième conserve sa position (365, −56) et sa taille (350 × 555). Son cadre intérieur de 330 × 198 affiche toute la couverture d'origine sans déformation. Le bouton appelle ArcadeVR.WhackAMole.WhackAMoleGameManager.Launch() après libération du simulateur du hub.

Les 44 fichiers de WhackAMole, .meta inclus, ont les mêmes empreintes Git que dans hanaa-game au commit 6f05f94. Tous les fichiers des jeux de Manal restent inchangés. Les dépendances XR existent déjà dans la branche. Aucun paquet ajouté au dépôt. Aucune référence active à Color Run détectée dans les scripts, les scènes et les paramètres. Les 32 GUID du module retiré ont été recherchés dans les fichiers suivis sous Assets et ProjectSettings. Le README du jeu importé décrit encore son contexte d'origine, y compris l'ancienne hypothèse de quatre cartes. Il a été conservé pour respecter l'identité du module.

Build Settings dans l'ordre ArcadeHub, SampleScene, MazeGame, FruitNinjaGame et WhackAMole. SampleScene existait déjà et ne possède aucune carte. Configuration Android contrôlée dans les fichiers du projet, ARM64, SDK minimum 29, initialisation XR et chargeur Oculus. Aucun APK construit, aucun essai sur casque physique.

## Recette

Unity 2022.3.62f3 en Play Mode avec rendu, sur une copie temporaire du projet car l'éditeur original était ouvert. La copie a utilisé le paquet Unity MCP du cache local. Les trois fichiers modifiés et les 44 fichiers importés ont été comparés par empreintes avec la copie testée. Les deux exécutions se sont terminées avec le code 0, sans erreur de compilation ni exception C# relevée.

- 40 validations du parcours d'intégration, dont les vérifications répétées au retour au hub. Contrôle du nombre de cartes, des titres, des dimensions, de la texture et du câblage XR. Les clics ont été envoyés aux boutons par les événements de pointeur Unity. Chaque bouton PLAY a chargé la scène attendue. Le test a rechargé le hub par code après Maze et Fruit Ninja. Il n'a pas joué une partie complète de ces deux jeux.
- Dans la partie lancée par la troisième carte, PLAY, PAUSE, RESUME, une nouvelle pause, RESTART et RETURN TO MENU ont fonctionné. Le test a vérifié la réinitialisation du score, du niveau et des vies et constaté le retour à ArcadeHub.
- 47 validations séparées du jeu importé, dont souris et clavier simulés, frappe, scores, protection, dix niveaux, victoire, simulateur F6 et retour au hub. Certaines couleurs et transitions sont forcées dans ce test. La capture de partie fournie provient du parcours d'intégration, au niveau 1 avec apparition naturelle.
- Le bouton de Fruit Ninja conserve sa couleur grise d'origine et a bien chargé la scène. Le rendu stéréo, les vibrations, la gâchette et le bouton B sur Quest restent à vérifier sur matériel.

## Anomalie observée

Les deux exécutions PC journalisent de manière répétée « Animator is not playing an AnimatorController » puis « Invalid Layer Index '-1' » dans MoleGloves.cs. La recherche des couches Point Layer et Thumb Layer renvoie −1 à l'initialisation. Les mains sont visibles mais ces poses peuvent être incomplètes. Le code du jeu et les animations ont été conservés à l'identique. Les résultats ne permettent pas de conclure sur ces poses avec des manettes physiques.

## Fichiers déjà ajoutés dans le commit externe 4528357

```text
A	Assets/ArcadeVR/WhackAMole.meta
A	Assets/ArcadeVR/WhackAMole/Animations.meta
A	Assets/ArcadeVR/WhackAMole/Animations/.gitkeep
A	Assets/ArcadeVR/WhackAMole/Audio.meta
A	Assets/ArcadeVR/WhackAMole/Audio/.gitkeep
A	Assets/ArcadeVR/WhackAMole/Editor.meta
A	Assets/ArcadeVR/WhackAMole/Editor/WhackPlayCheck.cs
A	Assets/ArcadeVR/WhackAMole/Editor/WhackPlayCheck.cs.meta
A	Assets/ArcadeVR/WhackAMole/Materials.meta
A	Assets/ArcadeVR/WhackAMole/Materials/Candy.shader
A	Assets/ArcadeVR/WhackAMole/Materials/Candy.shader.meta
A	Assets/ArcadeVR/WhackAMole/Materials/MoleGlove.shader
A	Assets/ArcadeVR/WhackAMole/Materials/MoleGlove.shader.meta
A	Assets/ArcadeVR/WhackAMole/Models.meta
A	Assets/ArcadeVR/WhackAMole/Models/.gitkeep
A	Assets/ArcadeVR/WhackAMole/Prefabs.meta
A	Assets/ArcadeVR/WhackAMole/Prefabs/.gitkeep
A	Assets/ArcadeVR/WhackAMole/README.md
A	Assets/ArcadeVR/WhackAMole/README.md.meta
A	Assets/ArcadeVR/WhackAMole/Scenes.meta
A	Assets/ArcadeVR/WhackAMole/Scenes/WhackAMole.unity
A	Assets/ArcadeVR/WhackAMole/Scenes/WhackAMole.unity.meta
A	Assets/ArcadeVR/WhackAMole/Scripts.meta
A	Assets/ArcadeVR/WhackAMole/Scripts/ArcadeRoom.cs
A	Assets/ArcadeVR/WhackAMole/Scripts/ArcadeRoom.cs.meta
A	Assets/ArcadeVR/WhackAMole/Scripts/MoleGloves.cs
A	Assets/ArcadeVR/WhackAMole/Scripts/MoleGloves.cs.meta
A	Assets/ArcadeVR/WhackAMole/Scripts/MoleInput.cs
A	Assets/ArcadeVR/WhackAMole/Scripts/MoleInput.cs.meta
A	Assets/ArcadeVR/WhackAMole/Scripts/MolePanel.cs
A	Assets/ArcadeVR/WhackAMole/Scripts/MolePanel.cs.meta
A	Assets/ArcadeVR/WhackAMole/Scripts/MoleRound.cs
A	Assets/ArcadeVR/WhackAMole/Scripts/MoleRound.cs.meta
A	Assets/ArcadeVR/WhackAMole/Scripts/MoleView.cs
A	Assets/ArcadeVR/WhackAMole/Scripts/MoleView.cs.meta
A	Assets/ArcadeVR/WhackAMole/Scripts/Synth.cs
A	Assets/ArcadeVR/WhackAMole/Scripts/Synth.cs.meta
A	Assets/ArcadeVR/WhackAMole/Scripts/WhackAMoleGameManager.cs
A	Assets/ArcadeVR/WhackAMole/Scripts/WhackAMoleGameManager.cs.meta
A	Assets/ArcadeVR/WhackAMole/Textures.meta
A	Assets/ArcadeVR/WhackAMole/Textures/WhackAMoleCover.png
A	Assets/ArcadeVR/WhackAMole/Textures/WhackAMoleCover.png.meta
A	Assets/ArcadeVR/WhackAMole/UI.meta
A	Assets/ArcadeVR/WhackAMole/UI/.gitkeep
```

## Fichiers locaux dans GitHub Desktop

M indique les modifications, D les suppressions et ?? les nouveaux fichiers non indexés.

```text
 M Assets/ArcadeVR/ArcadeHub.cs
 M Assets/ArcadeVR/ArcadeHub.unity
 D Assets/ArcadeVR/ColorRun.meta
 D Assets/ArcadeVR/ColorRun/Audio.meta
 D Assets/ArcadeVR/ColorRun/Audio/.gitkeep
 D Assets/ArcadeVR/ColorRun/Editor.meta
 D Assets/ArcadeVR/ColorRun/Editor/ArcadeHubPlayCheck.cs
 D Assets/ArcadeVR/ColorRun/Editor/ArcadeHubPlayCheck.cs.meta
 D Assets/ArcadeVR/ColorRun/Editor/ColorRunChecks.cs
 D Assets/ArcadeVR/ColorRun/Editor/ColorRunChecks.cs.meta
 D Assets/ArcadeVR/ColorRun/Editor/ColorRunMouseCheck.cs
 D Assets/ArcadeVR/ColorRun/Editor/ColorRunMouseCheck.cs.meta
 D Assets/ArcadeVR/ColorRun/Editor/ColorRunSceneBuilder.cs
 D Assets/ArcadeVR/ColorRun/Editor/ColorRunSceneBuilder.cs.meta
 D Assets/ArcadeVR/ColorRun/Materials.meta
 D Assets/ArcadeVR/ColorRun/Materials/ArcadeGlove.shader
 D Assets/ArcadeVR/ColorRun/Materials/ArcadeGlove.shader.meta
 D Assets/ArcadeVR/ColorRun/Materials/Neon.mat
 D Assets/ArcadeVR/ColorRun/Materials/Neon.mat.meta
 D Assets/ArcadeVR/ColorRun/Prefabs.meta
 D Assets/ArcadeVR/ColorRun/Prefabs/.gitkeep
 D Assets/ArcadeVR/ColorRun/Scenes.meta
 D Assets/ArcadeVR/ColorRun/Scenes/ColorRun.unity
 D Assets/ArcadeVR/ColorRun/Scenes/ColorRun.unity.meta
 D Assets/ArcadeVR/ColorRun/Scripts.meta
 D Assets/ArcadeVR/ColorRun/Scripts/ArcadeGloves.cs
 D Assets/ArcadeVR/ColorRun/Scripts/ArcadeGloves.cs.meta
 D Assets/ArcadeVR/ColorRun/Scripts/BluePointCollector.cs
 D Assets/ArcadeVR/ColorRun/Scripts/BluePointCollector.cs.meta
 D Assets/ArcadeVR/ColorRun/Scripts/ColorRunAudioManager.cs
 D Assets/ArcadeVR/ColorRun/Scripts/ColorRunAudioManager.cs.meta
 D Assets/ArcadeVR/ColorRun/Scripts/ColorRunGameManager.cs
 D Assets/ArcadeVR/ColorRun/Scripts/ColorRunGameManager.cs.meta
 D Assets/ArcadeVR/ColorRun/Scripts/ColorRunScoreManager.cs
 D Assets/ArcadeVR/ColorRun/Scripts/ColorRunScoreManager.cs.meta
 D Assets/ArcadeVR/ColorRun/Scripts/ColorRunSurface.cs
 D Assets/ArcadeVR/ColorRun/Scripts/ColorRunSurface.cs.meta
 D Assets/ArcadeVR/ColorRun/Scripts/ColorRunUIManager.cs
 D Assets/ArcadeVR/ColorRun/Scripts/ColorRunUIManager.cs.meta
 D Assets/ArcadeVR/ColorRun/Scripts/ColorTile.cs
 D Assets/ArcadeVR/ColorRun/Scripts/ColorTile.cs.meta
 D Assets/ArcadeVR/ColorRun/Scripts/DifficultyManager.cs
 D Assets/ArcadeVR/ColorRun/Scripts/DifficultyManager.cs.meta
 D Assets/ArcadeVR/ColorRun/Scripts/DynamicColorController.cs
 D Assets/ArcadeVR/ColorRun/Scripts/DynamicColorController.cs.meta
 D Assets/ArcadeVR/ColorRun/Scripts/HubCard.cs
 D Assets/ArcadeVR/ColorRun/Scripts/HubCard.cs.meta
 D Assets/ArcadeVR/ColorRun/Scripts/LevelManager.cs
 D Assets/ArcadeVR/ColorRun/Scripts/LevelManager.cs.meta
 D Assets/ArcadeVR/ColorRun/Scripts/LifeManager.cs
 D Assets/ArcadeVR/ColorRun/Scripts/LifeManager.cs.meta
 D Assets/ArcadeVR/ColorRun/Scripts/PlayerTileDetector.cs
 D Assets/ArcadeVR/ColorRun/Scripts/PlayerTileDetector.cs.meta
 D Assets/ArcadeVR/ColorRun/Scripts/TileGridManager.cs
 D Assets/ArcadeVR/ColorRun/Scripts/TileGridManager.cs.meta
 D Assets/ArcadeVR/ColorRun/Textures.meta
 D Assets/ArcadeVR/ColorRun/Textures/ColorRunCover.png
 D Assets/ArcadeVR/ColorRun/Textures/ColorRunCover.png.meta
 D Assets/ArcadeVR/ColorRun/UI.meta
 D Assets/ArcadeVR/ColorRun/UI/.gitkeep
 M ProjectSettings/EditorBuildSettings.asset
?? Reports/ArcadeVR/Integration-WhackAMole/ArcadeHub.png
?? Reports/ArcadeVR/Integration-WhackAMole/PlayMode.txt
?? Reports/ArcadeVR/Integration-WhackAMole/Rapport.md
?? Reports/ArcadeVR/Integration-WhackAMole/WhackAMole.png
```
