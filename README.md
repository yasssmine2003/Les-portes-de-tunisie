# Les Portes de Tunisie — بيبان تونس

Un jeu d'exploration et d'énigmes en 3D, réalisé avec Unity, qui fait voyager le joueur dans la Tunisie du XVIIIe siècle,
de la médina de Tunis jusqu'au Grand Erg oriental. Chaque lieu s'ouvre par une **porte** : on la mérite en observant,
en écoutant les artisans et en résolvant leurs défis.

Le joueur incarne un **jeune voyageur**. Le **Bey** lui confie les défis, et **Qattous**, le chat roux de la médina, le guide quand il bloque.
Le jeu est en français, avec des touches de derja, et tous les titres sont aussi en arabe.

---

## Le voyage

| Étape | Lieu | Ce qu'on y fait |
|---|---|---|
| **Ouverture** | Cinématique | Plans filmés, voix et musique : le voyageur arrive à Tunis. |
| **Médina de Tunis** | Rue principale, souks, quartier de la Zitouna, place du sabil | Quatre défis d'artisans, des découvertes à noter dans le carnet et des khamsas cachées. On part par **Bab el Bhar**. |
| **Sidi Bou Saïd** | Rue des artisans, cour, café, terrasse du Manar | Le fil de la **lanterne du guetteur** : l'atelier, les marques du cloutier, l'ordre des quatre lumières, puis la porte du désert. |
| **Sahara** | Grand Erg près de Douz, maison troglodyte de Matmata, ksar, oasis | Exploration libre avec une carte, des dromadaires, une chasse au trésor, et le drapeau à hisser au sommet de la grande dune. |

### Les défis de la médina
- **L'apprenti chaouachi**, au souk des Chaouachine : remettre dans l'ordre les étapes de fabrication de la chéchia, puis retrouver le rouge de la maison.
- **Le parfum de la mariée**, au souk el Attarine : résoudre l'énigme du parfumeur en dosant jasmin, fleur d'oranger, rose et ambre.
- **Le carreau manquant**, à l'échoppe des céramiques de Qallaline : rendre au panneau sa symétrie, puis appuyer sur **Valider**.
- **Le messager du Bey** : le suivre dans les ruelles et les sabats.

Chaque défi rapporte jusqu'à 3 étoiles, selon le temps mis et les indices utilisés. Une erreur n'est jamais punie, et le défi peut se rejouer.
La **jauge Mémoire** mesure la progression : 70 % viennent des défis, 20 % des découvertes et 10 % des khamsas.

---

## Commandes

| Action | Clavier / souris | Manette |
|---|---|---|
| Se déplacer | `ZQSD` / `WASD` ou flèches | Stick gauche |
| Courir | `Maj` | Gâchette droite |
| Interagir, tourner, poser | `E` (ou clic dans les énigmes) | `A` / Croix |
| Valider (carreau manquant) | `Entrée` ou bouton « Valider » | Curseur sur « Valider », puis `A` |
| Indice (Qattous) | `H` | `Y` / Triangle |
| Carnet de voyage | `J` ou `Tab` | Select |
| Carte des Portes | `M` | Start |
| Plan de la médina | `N` | Clic du stick droit |
| Chemin doré on/off | `G` | — |
| Effacer le repère | `X` | `X` / Carré |
| Menu, quitter un défi | `Échap` | `B` / Rond |

---

## Lancer le projet

1. Installer **Unity 6.6 (6000.6.0f1)**. Le projet utilise URP 17.6, Cinemachine, Input System et AI Navigation.
2. Cloner le dépôt et l'ouvrir dans Unity Hub. Le premier import prend plusieurs minutes, le temps de reconstruire le dossier `Library`.
3. Ouvrir `Assets/_Project/Scenes/Ouverture.unity` et lancer **Play**. Le voyage enchaîne ensuite les scènes de lui-même.

Pour arriver directement dans un lieu, ouvrez sa scène et lancez **Play** :

| Scène | Chemin |
|---|---|
| Ouverture | `Assets/_Project/Scenes/Ouverture.unity` |
| Médina de Tunis | `Assets/_Project/Scenes/Medina_01_MainStreet.unity` |
| Sidi Bou Saïd | `Assets/SidiBou/Scenes/SidiBou_RueDesArtisans.unity` |
| Sahara | `Assets/Sahara/Scenes/Sahara_GrandErg_Douz.unity` |

La sauvegarde est un fichier JSON unique : `portes_de_tunisie.json`, dans le dossier `Application.persistentDataPath`.

---

## Un monde généré par le code

Les scènes ne sont pas montées à la main : des **builders** et des **installateurs** en C#, dans les dossiers `Editor/`,
construisent la géométrie, les matériaux, les textures procédurales, les sons de synthèse et toute la couche de gameplay.
On peut les relancer sans risque : chacun ne remplace que les objets qu'il a créés lui-même.

Ils se trouvent dans le menu **Tools ▸ Portes de Tunisie** :
- **Build Medina Street** : reconstruit la médina.
- **Install Gameplay (player, cameras, interactions)** : réinstalle le joueur, les caméras, les défis, les cartes et Bab el Bhar.
- **Construire l'ouverture** : reconstruit la cinématique d'ouverture.
- **Sidi Bou Saïd ▸ Construire la rue des artisans (finie)** : reconstruit Sidi Bou Saïd.
- **Sahara ▸ Construire l'erg (Douz)** : reconstruit le désert (plusieurs minutes).
- **Personnages ▸ Installer les tenues régionales du voyageur** : remet les tenues du voyageur selon la région.
- **Effacer la sauvegarde** : repart d'une partie neuve.
- **Médina : musique** : branche la musique de la médina.

Le même menu propose aussi des tests automatiques en mode Play : défis, cartes, voyage Médina → Sidi Bou Saïd, parcours du Sahara.

### Musique de la médina
Le lecteur `MedinaAudioManager` est déjà en place : fondu d'entrée, boucle sans couture, fondu de sortie aligné sur les voyages.
Il attend le morceau **`Medina_Malouf_Background.wav`** (malouf : oud, qanun, ney).
Déposez le fichier dans `Assets/_Project/Art/Audio/Medina/Musique/`, puis lancez **Tools ▸ Portes de Tunisie ▸ Médina : musique**.

---

## Organisation du dépôt

```
Assets/
  _Project/            Socle commun et médina de Tunis
    Scripts/           Joueur, caméras, défis, progression (portes, voyages), cartes, interface, sauvegarde
    Editor/            Builders de la médina, installateurs, outils de test et de capture
    Ouverture/         Plans filmés et audio de la cinématique d'ouverture
    Art/, Prefabs/, UI/, Scenes/
  SidiBou/             Niveau Sidi Bou Saïd (scripts, builders, art, audio)
  Sahara/              Niveau Sahara (relief des dunes, Matmata, ksar, oasis, chasse au trésor)
Docs/                  Notes de conception par étape (défis, cartes, Zitouna, accessibilité, puzzles)
Tools/CharacterPipeline/  Scripts Blender (MPFB2) pour fabriquer le voyageur, ses tenues et ses animations
```

### Architecture du gameplay
- `SaveSystem` : sauvegarde JSON (progression, étoiles, découvertes, drapeaux, réglages).
- `GameEvents` : bus d'événements entre les systèmes.
- `ChallengeData`, `ChallengeManager`, `ChallengeRunner`, `ChallengeStation` : un défi = des données + une mécanique + l'artisan qui le présente.
- `QuestGiver` (le Bey) et `HintGuideCat` (Qattous) : quêtes et indices en 3 niveaux.
- `TravelDoor`, `SceneLoader`, `ArrivalPoint` : les portes de voyage et les passages d'une scène à l'autre.
- `JournalView`, `DialogueView`, `MinimapView` : carnet, dialogues bilingues et plan.
- `ArabicText` : affichage de l'arabe en uGUI (formes contextuelles, ligatures, sens droite-gauche).

---

## Fidélité historique
Le jeu se passe au **XVIIIe siècle**, et les reconstitutions sont signalées comme telles :
- à Sidi Bou Saïd, chaux blanche et portes de bois, de bleu ou de vert, mais pas de décor moderne ;
- les anachronismes connus, comme le thé à la menthe aux pignons, sont signalés dans le carnet ;
- dans le quartier de la Zitouna, le lieu de prière est respecté : aucun défi n'a lieu dans le sahn.

Le dossier `Docs/` détaille ces choix et les sources consultées.

---

## Ressources et crédits
- Police arabe **Amiri**, sous licence SIL OFL.
- Textures photographiques **Poly Haven** (CC0), teintées pour le désert de Douz.
- Captures de mouvement de la **CMU Graphics Lab Motion Capture Database**.
- Personnages créés avec **MPFB2** (MakeHuman pour Blender).
- Sons d'interface, de portes et des niveaux : générés par le code. Ce sont des sons de synthèse, à remplacer par de vrais enregistrements CC0 si on en dispose (voir `Docs/Phase1_Ressources_a_recuperer.md`).
