# Phase 1 : ressources libres de droits à récupérer

Tout ce qui est listé ici a déjà un **placeholder qui fonctionne** dans le jeu (dessin, matériau ou son généré par code).
Déposez le fichier au nom et à l'emplacement indiqués, puis relancez **Tools ▸ Portes de Tunisie ▸ Build Medina Street** :
le code charge le fichier s'il existe. Licence exigée : **CC0** (Poly Haven, ambientCG, Freesound filtré CC0, Kenney).

## Sons (WAV 48 kHz ou OGG, mono pour les sons spatialisés)

| Fichier attendu | Dossier | Usage | Où chercher (CC0) |
|---|---|---|---|
| `SFX_Cat_Meow_01.wav`, `_02`, `_03` | `Assets/_Project/Audio/Cat/` | Qattous qui appelle ou montre un indice | Freesound, filtre « Creative Commons 0 », recherche « cat meow short » |
| `SFX_Cat_Purr_Loop.wav` | `Assets/_Project/Audio/Cat/` | Qattous assis près de la bonne réponse | Freesound CC0 « cat purr » |
| `UI_Success_Bell.wav` | `Assets/_Project/Audio/UI/` | Réussite d'un défi (remplace l'arpège synthétisé) | Freesound CC0 « small bell chime » |
| `UI_Stud_Tick_01..04.wav` | `Assets/_Project/Audio/UI/` | Pose d'un clou, une étoile | Freesound CC0 « metal tink » / « nail tap » |
| `UI_Card_Slide.wav` | `Assets/_Project/Audio/UI/` | Échange de deux cartes (puzzle de la chéchia) | Kenney « UI Audio » (CC0) |
| `UI_Soft_Wood_Knock.wav` | `Assets/_Project/Audio/UI/` | « Pas tout à fait » (jamais punitif) | Kenney « Impact Sounds » (CC0) |
| `AMB_Souk_Voices_Loop.wav` | `Assets/_Project/Audio/Ambience/` | Rumeur du souk (Phase 1 bis : ambiance spatialisée) | Freesound CC0 « market crowd arabic » : **vérifier qu'aucune voix ne dit de texte identifiable** |

## Textures PBR (pour remplacer les textures procédurales des nouveaux objets)

| Fichier attendu | Dossier | Usage | Source CC0 conseillée |
|---|---|---|---|
| `T_Felt_Wool_{Albedo,Normal,Roughness}.png` | `Assets/_Project/Art/Textures/Challenges/` | Feutre des chéchias (les cinq rouges reprennent la même texture teintée) | ambientCG « Fabric » (feutre ou laine) |
| `T_Wood_Table_{Albedo,Normal,Roughness,AO}.png` | `Assets/_Project/Art/Textures/Challenges/` | Étal d'Am Hédi | Poly Haven « old planks » / « wood table worn » |
| `T_Cat_Fur_Albedo.png` | `Assets/_Project/Art/Textures/Challenges/` | Pelage roux tigré de Qattous | (peindre : pas de texture CC0 fiable pour un pelage) |

## Illustrations (à remplacer quand vous aurez un illustrateur)

| Sprite actuel (généré) | Dossier | Rôle |
|---|---|---|
| `UI_Chechia_1_Tricot` … `UI_Chechia_5_Forme` | `Assets/_Project/UI/Textures/Challenges/` | Cartes d'étapes du défi Chéchia (256 × 256, fond transparent) |
| `HC_Illustration_Chechia` | `Assets/_Project/UI/Textures/Challenges/` | Illustration de la carte patrimoine « La chéchia de Tunis » (512 × 384) |

Gardez le même nom : le sprite est remplacé partout. Si l'illustration n'est pas votre œuvre, indiquez-en la licence dans ce fichier.

## Police

`Assets/_Project/UI/Fonts/Amiri-Regular.ttf` est déjà installée (SIL Open Font License, `OFL-Amiri.txt` à côté).
