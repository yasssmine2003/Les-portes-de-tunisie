# Phase 1 (partie A) : socle des défis et défi 1 « L'apprenti chaouachi »

Scène : `Assets/_Project/Scenes/Medina_01_MainStreet.unity`, toujours générée par code (**Tools ▸ Portes de Tunisie ▸ Build Medina Street**).
Tout le nouveau gameplay est posé par `ChallengeInstaller`, appelé en une ligne depuis `MedinaGameplayInstaller`, sous `Gameplay/Runtime`.
L'architecture de la rue et de la Zitouna n'est pas modifiée.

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
| **Tools ▸ Test Challenges (Phase 1)** (nouveau) | **32 / 32** |
| Run Automated Playtest (M4) | **47 / 47** |
| Test Accessibility Routes (M6) | **69 / 69** |
| Test Zitouna Prayer Hall (M5) | 21 / 23 : **les 2 mêmes échecs que le rapport de référence M6**, antérieurs à la Phase 1 |

Les tests jouent sur une sauvegarde vierge en mémoire, sans toucher à la partie du joueur. Ils tournent aussi quand l'éditeur n'a pas le focus (`TestFocusGuard`).
Chaîne complète en ligne de commande : `-executeMethod PortesDeTunisie.EditorTools.ChallengeTestTools.RunAllFromCommandLine`.
Captures : `Screenshots/Phase1/`.

## 5. Ce qui reste dans la Phase 1
Défis 2 (parfums), 3 (carreau Qallaline, dans la boutique de céramique, pas dans le sahn) et 4 (messager, avec les ruelles à ajouter), puis les 5 khamsas cachées. Le socle est prêt : pour chaque défi, il faut une mécanique (`ChallengeRunner`), un asset `ChallengeData` et une station.
