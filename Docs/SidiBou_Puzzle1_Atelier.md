# Sidi Bou Saïd — Séquence 1 : « La lanterne inachevée » (atelier du cagier)

Spécification de la phase 4 (validée), implémentée en phase 5 : voir « État de l'implémentation » en fin de document.
Durée visée : 3 à 5 minutes. Difficulté : accessible, premier puzzle du chapitre.

## 1. Contexte narratif

Am Salah, le cagier de la cour des artisans, garde sur son établi un objet qu'il n'a jamais osé finir : la **lanterne du guetteur du Manar** (fanous). Son père l'a commencée pour l'homme qui veillait, la nuit, au sommet du cap. L'armature de bois et de fil de fer est faite. Il reste à monter ses quatre plaques de laiton ajouré, et Am Salah a oublié leur ordre.

> « Mon père disait qu'une lanterne mal montée égare le guetteur au lieu de le guider. Moi, je fais des cages… Toi, tu as l'œil d'un voyageur. »

Ce puzzle ouvre le fil du chapitre : la lanterne terminée est l'objet que les séquences suivantes compléteront (verres, huile) jusqu'à la terrasse. Le détail de ces séquences sera spécifié aux phases 6 à 8.

Motifs centraux des plaques : poisson, cyprès, soleil, goutte. Depuis le grand puzzle « Le Secret des Quatre Lumières » (voir Docs/SidiBou_QuatreLumieres.md), les quatre figures d'angle sont les quatre symboles de Bab Essahraa : feuille, croissant, vague, étoile.

## 2. L'objet et ses éléments (tout est en 3D, dans l'atelier existant)

| Élément | Où | Ce qu'on y voit |
|---|---|---|
| **La lanterne inachevée** | Sur l'établi d'Am Salah, posée sur un **plateau tournant** de bois | Armature carrée, 4 fenêtres vides, une mèche au centre |
| **Le rebord du plateau** | Sous chaque fenêtre | Un vent gravé en arabe : بحري *Bahri*, شرقي *Chergui*, قبلي *Guebli*, غربي *Gharbi*. Examiné : « *Bahri* : le vent qui vient de la mer » (et ainsi de suite) |
| **Les 4 plaques de laiton** | Pendues au râtelier, au-dessus de l'établi | Au centre, un motif ajouré (Poisson, Cyprès, Soleil, Goutte). Sur chaque bord vertical, la **moitié** d'une figure de clous ajourée |
| **La note du maître** | Épinglée à l'étagère au-dessus de l'établi | « Que le poisson regarde toujours la mer, et le guetteur ne se perdra jamais. » (dicton inventé, signalé au carnet) |

Les figures des bords sont les quatre lumières : **Vague, Étoile, Croissant, Feuille** (ex-Losange et ex-Arc, renommés et redessinés le 2026-12-08 ; mêmes indices, même solution).

## 3. Règles exactes

1. Chaque plaque entre dans n'importe quelle fenêtre, **toujours dans le même sens** (un crochet en haut de la plaque l'impose). On ne peut pas la retourner.
2. **Règle des angles** : à chaque angle de l'armature, le bord gauche d'une plaque touche le bord droit de la suivante (bords vus de l'extérieur, en tournant dans le sens horaire vu de dessus). Les deux moitiés doivent former une figure entière.
3. **Règle du guetteur** : le Poisson doit être dans la fenêtre de *Bahri*, le côté de la mer.
4. La lanterne est juste quand les 4 angles sont entiers **et** que le Poisson regarde *Bahri*.

Les bords des plaques :

| Plaque | Bord gauche | Bord droit |
|---|---|---|
| Poisson | Vague | Feuille |
| Cyprès | Étoile | Vague |
| Soleil | Croissant | Étoile |
| Goutte | Feuille | Croissant |

> Correction à l'implémentation (phase 5) : vue de l'extérieur, c'est le bord **gauche** d'une plaque qui touche la fenêtre suivante dans le sens horaire. Les colonnes « gauche » et « droit » ont donc été inversées par rapport à la version validée. Les figures de chaque angle, le raisonnement et la solution sont inchangés.

Chaque figure apparaît une seule fois sur un bord gauche et une seule fois sur un bord droit. La plaque qui suit une plaque donnée est donc toujours forcée.

## 4. Solution unique (vérifiée par énumération des 24 ordres)

| Fenêtre | Bahri (N) | Chergui (E) | Guebli (S) | Gharbi (O) |
|---|---|---|---|---|
| Plaque | **Poisson** | **Cyprès** | **Soleil** | **Goutte** |

Résultats de l'énumération :
- 4 ordres ont les 4 angles justes : ce sont les 4 rotations du même anneau. La règle du guetteur n'en garde qu'un.
- Aucun ordre n'a exactement 2 ou 3 angles justes : on en a 0, 1 ou 4. Chaque angle juste compte donc comme un vrai progrès.
- Raisonnement attendu :
  1. Lire les bords. La Vague est au bord gauche du Poisson, donc la plaque à bord droit Vague (le Cyprès) le suit, et ainsi de suite. On obtient l'anneau.
  2. Lire le rebord du plateau et la note. On fait tourner l'anneau pour que le Poisson soit devant *Bahri*.

## 5. Interaction (physique, pas d'interface plate)

- **Entrée** : dans l'atelier, l'invite « Examiner la lanterne inachevée » (E). Am Salah dit 2 ou 3 répliques courtes, puis la caméra passe en gros plan sur l'établi. Le flux reprend celui des défis de la médina (`ChallengeStation`).
- **Prendre une plaque** : clic (ou ↑/↓ puis E) sur une plaque du râtelier. Elle se décroche, avec un tintement de laiton, et vient devant la caméra. On peut la tourner pour lire ses bords (souris ou ←/→).
- **Poser** : clic sur une fenêtre, ou E pour la fenêtre de face. La plaque glisse dans les rainures (0,35 s, frottement de métal). Si la fenêtre est occupée, les deux plaques s'échangent.
- **Retirer** : clic sur une plaque posée. Elle revient en main.
- **Tourner le plateau** : Q/D, ou glisser à la souris. Le plateau fait un quart de tour avec un grincement de bois. On voit 2 faces à la fois.
- **Examiner** : le rebord affiche la traduction du vent sous la fenêtre de face. La note épinglée est lisible dans le champ.
- **Allumer** : quand les 4 fenêtres sont pleines, l'invite « Allumer la mèche » (Entrée ou clic sur la mèche) apparaît. C'est l'engagement du joueur, et Am Salah craque l'allumette.
- **Quitter** : Échap, sans pénalité. Les plaques posées restent en place jusqu'à la sortie de la scène.

## 6. Retours, animations, récompense

- **Pendant la pose** : quand deux moitiés se rejoignent, la figure entière se lit d'elle-même. Il n'y a ni son ni lumière tant que la mèche n'est pas allumée, pour ne pas donner la solution par essais.
- **Allumage, cas juste** :
  - la flamme monte ;
  - les 4 motifs et les 4 figures d'angle se projettent en taches de lumière sur les murs chaulés de l'atelier ;
  - le plateau fait lentement un tour ;
  - Am Salah se lève et l'oiseau de la cage du plafond chante ;
  - 2 répliques de fin.
- **Récompense et progression** :
  - le défi `sidibou.atelier` est marqué réussi dans la sauvegarde (étoiles et temps, comme dans la médina) ;
  - l'objet « La lanterne du guetteur » entre en besace, visible au carnet ;
  - une entrée de carnet « La lanterne du guetteur » (fanous, histoire du Manar) ;
  - un nouvel objectif ;
  - la lanterne finie reste sur l'établi, et revenir dans l'atelier ne relance pas le puzzle.

## 7. Indices progressifs (touche H, système d'indices existant, voix d'Am Salah)

| Étape | Niveau 1 (oriente) | Niveau 2 (montre) | Niveau 3 (solution) |
|---|---|---|---|
| Ordre | « Regarde les bords des plaques : à chaque angle, deux moitiés doivent faire un dessin entier. » | La Vague du Poisson s'éclaire, puis la moitié de Vague du Croissant | Une plaque mal placée s'éclaire avec sa bonne fenêtre |
| Orientation | « Une lanterne de guetteur a un côté qui compte plus que les autres. Mon père l'a écrit quelque part. » | La note épinglée et le mot بحري du rebord s'éclairent | La fenêtre *Bahri* s'éclaire et le Poisson se met à briller |

Après 3 échecs d'allumage, l'aide est proposée d'elle-même (réglage `autoHintAfterFailures` du système existant).

## 8. Cas d'échec (jamais punitifs, la mèche s'éteint et tout reste en place)

| Cas | Ce qui se voit | Ce que dit Am Salah |
|---|---|---|
| 0 ou 1 angle juste | La lumière fuit en éclats brisés aux angles faux ; les figures entières, elles, s'impriment nettement sur le mur | « La lumière se casse aux angles… Les plaques ne se répondent pas. » |
| 4 angles justes, Poisson ailleurs que sur *Bahri* | Projection parfaite, mais elle tombe sur le mur aveugle, pas vers la cour | « Elle est belle… mais elle regarde la terre. Relis la note de mon père. » |
| Allumer sans les 4 plaques | Impossible : l'invite n'apparaît pas | — |

## 9. Tests de validation (banc automatisé en mode Jeu, comme `allerretour`, et vidéo)

1. L'invite apparaît dans l'atelier ; E lance l'intro, puis le gros plan.
2. Prendre, poser, retirer, échanger : chaque plaque occupe une seule fenêtre et aucune ne se perd.
3. Rotation du plateau : 4 quarts de tour ramènent à l'état initial.
4. Un ordre avec 0 angle juste, allumé : échec, message « angles », état conservé.
5. Un ordre avec 1 angle juste : échec, la figure juste est projetée nettement.
6. Le bon anneau mal orienté : échec, message « orientation ».
7. La solution : réussite, projections, défi `sidibou.atelier` réussi, lanterne en besace, entrée de carnet.
8. Indices 1 à 3 sur chaque étape ; l'aide est proposée après 3 échecs.
9. Échap en cours de puzzle : retour au jeu sans pénalité.
10. Après la réussite : revenir dans l'atelier ne relance pas le puzzle ; aller-retour vers la médina, puis retour : la lanterne et le défi sont toujours là, sans doublon au carnet ni en besace.
11. Non-régression : `allerretour`, `journey`, `ruetest`.
12. Vidéo de la résolution au clavier : 2 erreurs, puis la solution.

## Mise en œuvre prévue (réutilisation, aucun système concurrent)

- Un `ChallengeManager` pour la région « Sidi Bou Saïd » (`regionName`). Cela corrige au passage la jauge du HUD, qui affiche aujourd'hui « Mémoire de la Médina » à Sidi Bou.
- `ChallengeData` `sidibou.atelier`, avec intro, outro et indices.
- `ChallengeStation` sur l'établi.
- Nouveau runner `LanternChallenge : ChallengeRunner`, pour la mécanique 3D seulement.
- `KeyItemData` « item.fanous.manar », pour la besace et le carnet.
- La géométrie (lanterne, plateau, plaques, note) est construite par le builder de la rue, dans un nouveau fichier partiel `SidiBouRueBuilder.Lanterne.cs`. Il ne touche pas à l'atelier existant, à part la place libérée sur l'établi.
- Pas de fragment de porte : la porte de la crique reste hors périmètre.

## État de l'implémentation (phase 5)

- Code : `Assets/SidiBou/Scripts/Defis/LanternChallenge.cs` (mécanique), `Assets/SidiBou/Editor/Rue/SidiBouRueBuilder.Lanterne.cs` (géométrie, textures, données), sons `SB_Lanterne_*` (AudioSB).
- Données : `CH_SB_Atelier_Lanterne` (`sidibou.atelier`), objet `ITEM_FanousManar` (`item.fanous.manar`, Resources/Items), entrée `DISC_SB_Lanterne` (`sidibou.lanterne`), drapeau d'objectif `sidibou.objectif.verres`.
- Le rebord gravé des vents est fixe ; Bahri est du côté de la porte de l'atelier (face au joueur), Chergui à sa gauche. Le plateau porte la lanterne et tourne par quarts de tour.
- Clavier : [Z][S] choisir (plaques du râtelier, fenêtre de face, note, mèche ; en main : poser, reposer au râtelier, échanger), [E] valider, [Q][D] tourner, [H] indice, [Échap] quitter. Souris : clic sur une plaque, une fenêtre visible, la note ou la mèche. La rotation à la souris par glissement n'est pas faite.
- Ajout au système commun : la voix des indices est réglable par défi (Am Salah au lieu du chat de la médina), la jauge prend le nom de la région (« Mémoire de Sidi Bou Saïd »), une station peut refuser de relancer un défi réussi.
- Test : commande `lanterne` / `lanternevideo` (déclencheur Sidi Bou), rapport `Screenshots/Lanterne/report.txt`.

## Raccord « Le Secret des Quatre Lumières » (2026-12-08)

- À la réussite, après le tour du plateau, Am Salah nomme les figures des angles dans l'ordre du tour (vague, étoile, croissant, feuille) et chaque angle s'éclaire à son tour. Cet ordre n'est ni la solution finale ni son inverse.
- Fin dialoguée : le maâlem Brahim (père d'Am Salah, personnage inventé) a gravé les quatre lumières sur la serrure de Bab Essahraa ; leur ordre est « cloué » sur les portes des passages. Objectif : `sidibou.objectif.clous`.
- Sauvegarde : drapeau `sidibou.symboles` et entrée de carnet `sidibou.lumieres` (« Les quatre lumières », catégorie Énigme). Une sauvegarde où le défi était déjà réussi les reçoit au chargement de Sidi Bou, une seule fois.
- Indice de niveau 3 (ordre) : il donne maintenant la méthode (partir du poisson, suivre les moitiés) en plus de la fenêtre éclairée.
