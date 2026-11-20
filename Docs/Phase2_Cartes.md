# Phase 2 : la carte des Portes et le plan de la médina

Tout est généré par code et posé par `MapInstaller`, appelé en une ligne depuis `MedinaGameplayInstaller` (**Tools ▸ Portes de Tunisie ▸ Build Medina Street**).
La géométrie de la médina n'est pas modifiée.

## 1. La carte des Portes ([M], ou menu Échap ▸ « La carte des Portes »)
- **Rendu** : carte ancienne de la Tunisie à l'encre et à l'aquarelle sur parchemin, dessinée en code à partir de coordonnées réelles simplifiées :
  - la côte, les frontières en pointillés, Djerba, les Kerkennah ;
  - le chott el-Jérid, la Dorsale (en chevrons) et la Medjerda ;
  - des hachures côtières à l'ancienne, des rose des vents, des bords usés.
- L'ouverture est animée : le parchemin se déroule entre deux rouleaux, avec un son de papier.
- **Encart du golfe de Tunis.** À l'échelle du pays, la Médina, Carthage et Sidi Bou Saïd sont à moins de 20 km les unes des autres, et leurs marqueurs se superposeraient. Comme sur les cartes anciennes, un encart agrandi les montre, avec le lac de Tunis, La Goulette et le cap de Carthage. Un cadre rouge indique sa zone sur la carte du pays.
- **Lieux réels** (coordonnées WGS84 arrondies) :
  - Médina de Tunis (36,798 N ; 10,171 E), disponible ;
  - Sidi Bou Saïd (36,871 N ; 10,345 E), scellé ;
  - portes futures en silhouettes : Carthage, Kairouan, El Jem, Dougga, Djerba, Tozeur.
- **Trois états** :
  - *verrouillé* : silhouette grise et sceau de cire ;
  - *disponible* : lueur dorée pulsante ;
  - *terminé* : couleur, et étoiles obtenues sur le total.
- **Fiche** au survol ou à la sélection ([←][→]) : nom FR/AR, illustration, accroche, défis faits et à faire, pourcentage ou étoiles, action.
- **Révélation.** Quand les 4 fragments de la médina sont réunis, la carte s'ouvre d'elle-même après le dernier défi. Une ligne d'encre se dessine point par point de Tunis vers Sidi Bou Saïd, au-dessus du golfe. Le sceau tremble, se brise en deux avec des étincelles, et Sidi Bou Saïd devient disponible : « La Porte de la Mer vous appelle ». C'est sauvegardé (drapeau `map.sidibou.revealed`).
- **Voyage rapide** : « Retourner à l'entrée de la médina » (fondu au parchemin), ou chargement asynchrone d'une autre scène, avec une phrase FR/AR (`SceneLoader`, réutilisé en Phase 3). Sidi Bou Saïd affiche « Le chemin passe par Bab el Bhar » tant que sa scène n'existe pas : c'est la Phase 3 qui ouvrira la porte.

## 2. Le plan de la médina (médaillon en bas à droite ; [N] ou clic : vue agrandie)
- **Généré depuis la vraie scène**, une seule fois au chargement (coût nul ensuite) :
  1. une caméra orthographique filme la scène de dessus dans une RenderTexture, sans les personnages ni les effets ;
  2. les zones praticables viennent du NavMesh d'exécution : les rues apparaissent même sous les auvents du souk, et les toits sont exclus par la hauteur ;
  3. le shader `Hidden/PortesDeTunisie/MinimapInk` (`Assets/_Project/Shaders/MinimapInk.shader`) fait des lavis de parchemin, des contours à l'encre (Sobel), un trait appuyé au bord des rues et des hachures sur le bâti.
- **Repères** (`MinimapIcon`) : la Zitouna (minaret), les souks, la fontaine, la Première Porte, la ruelle de l'est, la placette de la mer, le Bey (chéchia), les 4 défis (couleur selon l'état), et le messager pendant sa course. Le joueur est une flèche orientée.
- **Brouillard d'exploration** : les ruelles se dévoilent dans un rayon de 7 m autour du voyageur. Il est sauvegardé (masque 128 × 128 en base64 dans la sauvegarde unique). La vue agrandie affiche le pourcentage de ruelles explorées.
- **Marqueur** : [E] ou clic sur le plan pour le poser, [X] pour l'effacer. Il devient l'objectif actif.
- **Chemin de pas dorés** vers l'objectif actif : le marqueur, sinon le Bey, sinon le prochain défi, sinon la placette de la mer. Ce sont des empreintes gauche/droite posées le long du chemin NavMesh, avec une vague lumineuse. [G] ou le menu les désactive.
- **Voyage rapide dans la médina** : [E] ou clic sur un repère déjà exploré. Pour la Zitouna, on arrive sur le parvis, jamais dans la mosquée.

## 3. Le menu (Échap)
Il propose : reprendre, la carte des Portes, le plan, le carnet, le volume général, les paroles d'ambiance (affichées ou masquées), le chemin doré, quitter. Le jeu est en pause pendant le menu.
Le remappage des touches reste à faire : les surcharges sont déjà prévues dans la sauvegarde (`settings.bindingOverrides`).

## 4. Détails techniques
- La touche M est liée **par caractère** (`<Keyboard>/#(m)`), car sur AZERTY le M n'est pas à la place du M QWERTY. Les autres touches restent liées par position, comme ZQSD.
- Un repère de verrou (`GameState.ChangedThisFrame`) empêche qu'une même pression sur Échap ferme un écran et en ouvre un autre.
- Données éditables : `ScriptableObjects/Locations/LOC_*.asset` et `MapConfig.asset`. Pour regénérer les grandes cartes, supprimer `UI/Textures/Maps/MAP_*.png` puis reconstruire.

## 5. Tests
**Tools ▸ Portes de Tunisie ▸ Test Maps (Phase 2)**, rapport dans `Temp/MapPlaytest/report.txt`. Captures dans `Screenshots/Phase2/`.
