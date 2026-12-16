# Whack-a-Mole VR

## Ouvrir la scène

Dans Unity 2022.3.62f3, ouvrir `Assets/ArcadeVR/WhackAMole/Scenes/WhackAMole.unity` en mode Single puis lancer Play. Le seul objet de conception est WHACK-A-MOLE VR. La salle, le rig XR, les mains, le panneau et les sons sont instanciés à l'exécution. Les dossiers Animations, Audio, Models, Prefabs et UI sont réservés à de futurs assets éditables.

Dans l'Inspector, régler Drop (distance verticale entre les yeux et le plateau, en mètres) et Stages avant le lancement. Chaque entrée définit objectif, durée en secondes, nombre maximum, probabilités rouge et dorée entre 0 et 1, et intervalle minimal entre deux apparitions.

## Commandes

- Sur PC, donner le focus à Game, viser avec la souris et cliquer avec le bouton gauche. Échap suspend ou reprend la partie. R recale le plateau. La position est fixe et les neuf emplacements sont accessibles sans marcher.
- Sur Quest, regarder vers l'avant pendant le chargement. Viser au laser et utiliser la gâchette droite pour les menus et les frappes à distance. B suspend ou reprend la partie. Aucun mouvement de frappe physique n'est nécessaire.
- Dans l'éditeur sans casque, F6 active ou désactive le prefab XR Device Simulator du projet. En mode simulateur, utiliser les commandes de ce prefab pour piloter le casque et la manette droite.

## Partie

PLAY lance le premier niveau. Une taupe brune rapporte 1 point et une dorée 5. Une rouge touchée coûte un cœur puis déclenche deux secondes de protection. Un raté ne coûte rien. Le joueur commence avec cinq cœurs. Le score du niveau repart de zéro après chaque objectif, les vies et le total sont conservés. La dixième réussite déclenche VICTORY. À zéro cœur, GAME OVER s'affiche. RESTART remet la partie à zéro. Le record local utilise la clé PlayerPrefs `ArcadeVR.WhackAMole.Best`.

RETURN TO MENU ferme d'abord l'aide. Depuis les autres écrans, il ouvre ArcadeHub si cette scène est chargeable, sinon le menu local. En pause, RESUME retrouve les mêmes taupes et les mêmes durées restantes.

## Tests reproductibles

Dans l'éditeur hors Play Mode et sans casque, utiliser **Tools → ArcadeVR → Test Whack-a-Mole PC**. Consulter les lignes [Whack] de la Console. Le test utilise une souris Input System virtuelle, force certaines couleurs et accélère les transitions pour vérifier les règles. Il restaure le record à la fin du parcours. Éviter de l'interrompre en cours de route.

Pour la recette sur Quest, tester la hauteur assis et debout, le laser des menus, les neuf frappes à distance, les vibrations, B, la lisibilité en stéréo, le retour au hub et la fluidité au niveau 10. Contrôler les temps de trame sur l'appareil avant livraison.

## Intégration future

1. Conserver la scène WhackAMole activée dans les Build Settings ainsi que ArcadeHub. Vérifier séparément la présence de ColorRun dans la liste finale.
2. Dans le hub à quatre jeux, ajouter une carte **WHACK-A-MOLE VR** utilisant `Textures/WhackAMoleCover.png` comme Sprite ou Texture2D.
3. Relier la sélection à `ArcadeVR.WhackAMole.WhackAMoleGameManager.Launch()`. La méthode charge WhackAMole en mode Single. Ne pas conserver un deuxième rig XR ou EventSystem actif.
4. Tester le trajet hub → jeu → pause → RETURN TO MENU → hub, puis les trois autres cartes. Aucun changement du hub n'est requis pour tester la scène seule.

Les gants et leur shader sont des adaptations locales de ceux de Color Run. Le rig Starter Assets, les actions XRI et les squelettes Oculus sont référencés sans modifier leurs fichiers.
