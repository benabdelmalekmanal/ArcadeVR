# ArcadeVR • Whack-a-Mole et ArcadeHub

Branche vérifiée avant et après intervention, **integration-arcade**, HEAD 908f93d. Aucun commit, push, merge ou changement de branche. Deux modifications locales existaient déjà dans ArcadeHub.cs et WhackAMoleCover.png. Le PNG et son .meta sont inchangés pendant cette intervention. Il s'agit du visuel néon 1086 × 1448 précédemment approuvé depuis Téléchargements. Les fichiers de Maze et Fruit Ninja, les ressources XR partagées, les paramètres Android et la version Unity sont intacts.

[Capture du hub](ArcadeHub.png) · [Capture de la partie](WhackAMole.png) · [Contrôles Play Mode](PlayMode.txt)

## Interaction et présentation

La frappe est validée sur le front de pression de la souris ou de la gâchette droite. Le score ou la perte de vie est appliqué immédiatement. Le capteur est désactivé et le maillet rejoint le point de frappe puis revient en 180 ms. Une nouvelle frappe le redirige sans délai. Les règles et les dix entrées Stages sont intactes.

Les trois cartes font 350 × 555 unités UI, avec 15 unités d'écart. Les images font 306 × 408, les titres ont une taille de 29 et les boutons font 330 × 58. Alignement par RectTransform dans le hub à l'exécution. La couverture néon occupe tout le cadre au format 3:4. Les deux autres aperçus sont recadrés au centre sans réécriture des textures.

Les couches Point Layer et Thumb Layer existent dans les deux contrôleurs Oculus. Le script les interrogeait dès la création des gants, alors que la hiérarchie de la manette pouvait encore être inactive. Les indices −1 étaient ensuite conservés. La liaison attend désormais un Animator initialisé et vérifie les limites avant chaque utilisation.

## Audio et ajout de la chanson

Trois AudioSource locales à Whack-a-Mole. Musique à 35 %, effets à 80 %, interface à 60 %. Les sons sont synthétisés localement et les effets utilisent PlayOneShot. Les signaux distinguent la frappe normale, le bonus et son scintillement, la rouge, la perte de vie, la fin de niveau, le passage au suivant, la défaite, la victoire et la confirmation des boutons.

1. Placer le MP3 ou WAV autorisé dans Assets/ArcadeVR/WhackAMole/Audio/, par exemple I_Follow_Rivers.mp3.
2. Ouvrir Assets/ArcadeVR/WhackAMole/Scenes/WhackAMole.unity hors Play Mode. Sélectionner WHACK-A-MOLE VR.
3. Dans Whack AMole Game Manager, section Audio, glisser le clip dans Background Music. Ajuster les trois volumes si nécessaire, puis sauvegarder la scène. Le nom seul ne suffit pas à affecter le clip.
4. Lancer PLAY. Un champ vide sélectionne la boucle originale de secours. Aucun enregistrement de Lykke Li n'a été fourni ni téléchargé.

## Vérifications et limites

Deux exécutions Unity 2022.3.62f3 en Play Mode sur une copie temporaire synchronisée, avec rendu et cache local. Les empreintes des fichiers concernés ont été comparées à celles de la copie testée. Compilation réussie, sorties 0. Un message de canal fermé du compilateur est apparu au premier lancement, sans échec de compilation. Zéro occurrence des avertissements Animator ciblés sur les deux parcours.

- 68 contrôles du jeu. Souris et clavier simulés, absence de frappe au survol, bonus immédiat, refus du double comptage et frappe suivante sans attendre. Tests de pause, reprise, aide, retour, redémarrage, protection, défaite, dix niveaux, victoire, record et bascule F6. Les tests accélèrent des transitions et imposent certaines couleurs. Relance possible via Tools → ArcadeVR → Test Whack-a-Mole PC, avec certains contrôles réservés au mode batch.
- 55 contrôles d'intégration, dont les vérifications répétées de géométrie et de configuration XR après retour au hub. Clics de pointeur Unity sur les trois boutons. Démarrage de Maze, entrée en jeu de Fruit Ninja après le compte à rebours et partie de Whack-a-Mole. Retour de Fruit Ninja déclenché par le test. Les deux premiers jeux n'ont pas été parcourus en entier. Les captures proviennent du parcours du hub, en 1920 × 1080.
- Lecture simultanée de la musique et de l'effet de bonus constatée sur les sources. Signal de sortie non nul, boucle observée, curseur stable en pause, reprise, redémarrage sans duplication, arrêts de fin de partie et destruction de la source au retour au hub. La perception auditive et le mixage de la future chanson restent à valider à l'écoute.
- Android ARM64, SDK minimum 29, chargeur Oculus et module Android présents. Vérification logicielle du rayon XR, du module UI, de l'action de gâchette et du simulateur. Aucun APK construit ni casque physique testé. Restent à vérifier sur Quest la gâchette, B, les vibrations, le son et le confort du geste.

## Inventaire Git

M indique les fichiers modifiés par rapport à HEAD, dont le PNG déjà présent localement. ?? indique les fichiers créés pour ce rapport.

```text
 M Assets/ArcadeVR/ArcadeHub.cs
 M Assets/ArcadeVR/WhackAMole/Editor/WhackPlayCheck.cs
 M Assets/ArcadeVR/WhackAMole/Scenes/WhackAMole.unity
 M Assets/ArcadeVR/WhackAMole/Scripts/MoleGloves.cs
 M Assets/ArcadeVR/WhackAMole/Scripts/MoleInput.cs
 M Assets/ArcadeVR/WhackAMole/Scripts/MolePanel.cs
 M Assets/ArcadeVR/WhackAMole/Scripts/Synth.cs
 M Assets/ArcadeVR/WhackAMole/Scripts/WhackAMoleGameManager.cs
 M Assets/ArcadeVR/WhackAMole/Textures/WhackAMoleCover.png
?? Reports/ArcadeVR/WhackAMole-Final/ArcadeHub.png
?? Reports/ArcadeVR/WhackAMole-Final/PlayMode.txt
?? Reports/ArcadeVR/WhackAMole-Final/Rapport.md
?? Reports/ArcadeVR/WhackAMole-Final/WhackAMole.png
```
