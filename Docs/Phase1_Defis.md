# Phase 1 : système de défis de la médina (4 défis et 5 khamsas)

Scène : `Assets/_Project/Scenes/Medina_01_MainStreet.unity`, toujours générée par code (**Tools ▸ Portes de Tunisie ▸ Build Medina Street**).
Tout le nouveau gameplay est posé par `ChallengeInstaller`, appelé en une ligne depuis `MedinaGameplayInstaller`, sous `Gameplay/Runtime`.
Partie A : socle et défi 1. Partie B : défis 2 à 4, la ruelle de l'est et les khamsas (section 6).
L'architecture existante n'est modifiée qu'à un endroit : la maison L z 32..37 de la place est percée d'une entrée couverte vers la nouvelle ruelle de l'est (section 6).

## 1. Décisions prises avec vous
- **Le Bey devient un personnage non joueur**, donneur de quêtes. Il se tient au début de la rue, et son prefab `P_Player_Bey` n'est pas modifié : l'instance perd seulement le contrôle joueur.
- **Le joueur incarne un jeune voyageur** (`P_Player_Voyageur`) : chemise blanche, sedria indigo, sarouel, chéchia, besace, carte et clé. Il a le même squelette de pivots que le Bey, donc la même animation et le même contrôleur.
- **Qattous**, chat roux de la médina, est le guide des indices.
- **Arabe** : l'interface existante est en Text uGUI, pas en TextMeshPro, et RTLTMPro aurait imposé de migrer toute l'interface. J'ai donc écrit `ArabicText`, qui gère les formes contextuelles, les ligatures lam-alif et le sens droite-gauche. La police utilisée est Amiri (licence OFL). Le rendu a été vérifié à l'écran.

## 2. Architecture (réutilisable par tous les niveaux)
| Brique | Rôle |
|---|---|
| `GameEvents` | Bus d'événements C# : défi (état, réussite, erreur, indice), fragment, carte, jauge, drapeaux, secrets |
| `SaveSystem` | Une seule sauvegarde JSON (`persistentDataPath/portes_de_tunisie.json`), écriture atomique. Contient défis, étoiles, fragments, cartes, découvertes, drapeaux, secrets, cinématiques vues, brouillard (Phase 2) et réglages (volumes, sous-titres, touches) |
| `ChallengeData` (ScriptableObject) | id, titre FR/AR, lieu, description, dialogues, récompenses, conditions, temps de référence, indices sur 3 niveaux par étape |
| `HeritageCardData`, `DoorPatternData` | Carte patrimoine (illustration, histoire, sources) ; motif de clous sous forme de positions (servira aussi à la porte de la Phase 3) |
| `ChallengeManager` | États Verrouillé / Disponible / En cours / Réussi, chronomètre, étoiles, récompenses, jauge Mémoire |
| `ChallengeRunner` (abstrait) | Mécanique d'un défi : [H] indice, Échap pour quitter sans pénalité, indice proposé automatiquement après 3 erreurs, bandeau de défi |
| `ChallengeStation` | L'artisan : plan rapproché, place du joueur, dialogues, mécanique, récompense, dialogue de fin. Le défi se rejoue pour gagner des étoiles |
| `QuestGiver` | Le Bey : il confie les défis (drapeau `bey.intro`), présente Qattous, puis commente la progression |
| `HintGuideCat` | Qattous suit le joueur. [H] en exploration : il conduit au prochain défi en attendant le joueur. [H] en défi : il va se poster près de l'indice |
| Interface | `DialogueView` (dialogues et sous-titres FR + AR), `MemoryGaugeView`, `RewardFX`, carnet de voyage à 4 onglets (`JournalView`), `PatternPreview` |

**Étoiles** : 3 sous le temps de référence et sans indice ; 2 avec au plus un indice et moins de 2 fois le temps ; 1 si le défi est réussi.
**Jauge Mémoire** : 70 % défis, 20 % découvertes, 10 % khamsas cachées.

## 3. Défi 1 : « L'apprenti chaouachi » (Souk des Chaouachine)
1. **Ordre** : 5 cartes illustrées (Tricot à l'Ariana, Foulage à El Battan, Cardage à El Alia, Teinture à Zaghouan, Mise en forme à Tunis), mélangées sans qu'aucune soit déjà à sa place. Chaque vérification fixe en or les cartes bien placées : on progresse toujours.
2. **Observation** : 5 chéchias posées sur l'étal, une seule a le rouge des chéchias de la vitrine. Une erreur met simplement la chéchia de côté.
- Indices : 1 oriente (le panier de laine, la vitrine), 2 montre (deux étapes se placent, deux chéchias s'écartent), 3 donne la solution.
- Récompense : fragment « Le croissant » (30 clous), carte « La chéchia de Tunis », étoiles, jauge Mémoire à 70 %.
- Commandes : clavier, manette et souris.

**Faits affichés et sources** (gardées dans l'asset de la carte) : étapes et lieux d'après fr.wikipedia « Chéchia » et en.wikipedia « Chechia ». L'origine andalouse est mentionnée **sans date**, car les sources divergent.

## 4. Tests
| Test | Résultat |
|---|---|
| **Tools ▸ Test Challenges (Phase 1)** (4 défis, khamsas, carnet) | **60 / 60** |
| Run Automated Playtest (M4) | **47 / 47** |
| Test Accessibility Routes (M6) | **69 / 69** |
| Test Zitouna Prayer Hall (M5) | 21 / 23 : **les 2 mêmes échecs que le rapport de référence M6**, antérieurs à la Phase 1 |

Les tests jouent sur une sauvegarde vierge en mémoire, sans toucher à la partie du joueur. Ils tournent aussi quand l'éditeur n'a pas le focus (`TestFocusGuard`).
Chaîne complète en ligne de commande : `-executeMethod PortesDeTunisie.EditorTools.ChallengeTestTools.RunAllFromCommandLine`.
Captures : `Screenshots/Phase1/`.

## 6. Partie B : défis 2 à 4, ruelle de l'est, khamsas

| Défi | Lieu | Mécanique | Récompense |
|---|---|---|---|
| 2. « Le parfum de la mariée » | Parfumerie de la rue (souk el Attarine) | Énigme du parfumeur. On verse des mesures de jasmin, de fleur d'oranger, de rose et d'ambre dans une fiole. Le liquide et la fumée prennent la couleur du mélange. « Présenter » : le parfumeur commente ce qui manque ou déborde, sans punition. « Vider » recommence. | Fragment « Le cyprès », carte « Le souk el Attarine » |
| 3. « Le carreau manquant » | Échoppe des céramiques du souk de la Zitouna (**hors de la mosquée**) | Panneau 4 × 4 : quatre rosaces de quatre carreaux tournés d'un quart de tour. Il faut réorienter les carreaux et poser les trois manquants, en écartant l'intrus du plateau (pétales verts au lieu de bleus). Le panneau se valide de lui-même, sans chronomètre affiché. | Fragment « L'étoile à huit branches », carte « Les carreaux de Qallaline » |
| 4. « Le messager du Bey » | De la rue jusqu'à l'impasse de la nouvelle ruelle | Slah court de la rue jusqu'à une maison cachée. Il attend si on traîne mais reste visible. S'il est hors de vue plus de 3 s, il est perdu : il file, et ses pétales de jasmin restent au sol. On termine en atteignant la porte entrouverte. Le joueur garde la main. Le défi se débloque après les trois artisans. | Fragment « Le poisson », carte « Ruelles, impasses et sabats » |
| Bonus : 5 khamsas | Rue, passage voûté, fontaine, ruelle, impasse | Un petit reflet doré attire l'œil. [E] pour observer. La cinquième débloque le succès « La main de la médina ». | Jauge Mémoire (10 %) |

**La ruelle de l'est** (`MessengerAlleyBuilder`) part de la place de la fontaine, **en face de l'entrée de la Zitouna**, vers l'est, donc vers la mer. Dans la vraie médina, la rue Jamaa ez-Zitouna relie la Grande Mosquée à Bab el Bhar. On y trouve :
- une entrée couverte ;
- une ruelle de 2,6 m de large avec un sabat ;
- une impasse terminée par une maison à la porte entrouverte (vestibule éclairé) ;
- une petite placette fermée à l'est, réservée à la Porte de la Mer (Phase 3).

Elle est construite avec les modules de façade de la rue (murs pleins de 3 m avec collisions) et filmée par trois plans fixes. La graine aléatoire de la maison supprimée est consommée pour que les autres façades restent identiques.

**Faits affichés** (sources dans chaque asset) :
- souk el Attarine : fondé en 1240 par le hafside Abou Zakariya Yahya ; jasmin, eau de rose, ambre, henné ;
- Qallaline : nom du quartier, apogée aux XVIIe et XVIIIe siècles, bleu, vert et jaune ocre, exportations, déclin au XIXe siècle ;
- médina de Tunis : inscrite au patrimoine de l'UNESCO en 1979, avec ses impasses et ses sabats.

La recette du parfum est une fiction du jeu, présentée comme une devinette, non comme une tradition. Le mechmoum (bouquet de jasmin) et la fleur d'oranger du Cap Bon sont des réalités tunisiennes.

**Ce que je surveillerais en vrai test de joueurs :**
- *Parfum* : la devinette doit se comprendre seule. La rose est un piège assumé, et le parfumeur le dit avec humour.
- *Carreau* : la règle du « cœur jaune vers le centre » se voit très vite. L'intrus fait la différence entre 2 et 3 étoiles.
- *Messager* : à 2,5 m/s, il faut presser le pas avec [Maj]. On le perd surtout aux deux virages : celui de la place vers la ruelle, et celui de l'impasse.

## 7. Reste à faire
- La mini-carte de la Phase 2 sera branchée au défi du messager : trace des pétales et icône du messager.
- Les voix, et les sons et textures CC0 de `Phase1_Ressources_a_recuperer.md`.
- Les remplacements d'illustrations, qui gardent les mêmes noms de sprites.
