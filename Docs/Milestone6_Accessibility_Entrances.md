# Milestone 6: Medina accessibility, grand entrances and navigation fixes

Scene: `Assets/_Project/Scenes/Medina_01_MainStreet.unity`. It is still generated entirely by code: full rebuild with **Tools ▸ Portes de Tunisie ▸ Build Medina Street**. Nothing was edited by hand in the scene.
The existing architecture, player controller, camera system, interactions, journal and autonomous exploration are kept. The changes are targeted and listed below.

## 1. Diagnosis (inspected in the live scene before changing anything)

| Reported problem | What the scene actually showed | Root cause |
|---|---|---|
| The Bey gets blocked by the Zerbiya at the souk entrance | Physically, the lane is clear: carpets, hangings and cushions have **no colliders**. The narrowest gap between solid props is ≥ 2.8 m, and the gateway is 2.4 m. But the gateway camera (zone H) sat at local z 12.2, **0.4 m behind the mergoum on the cloth line (z 11.8)**: from the first step into the souk, the whole screen was a carpet (see `Screenshots/M6/Diagnosis_Before/BEFORE_Zone_H_Zitouna_Gateway.png`). | **Camera.** In the same zone the shot looked *back* towards the square. Once the held camera reference was released (any correction of more than 40°), "forward" meant "back to the square", so the player bounced between the square and the gateway. |
| Entering the Great Mosque is problematic | The steps (7 × 0.17 m, step offset 0.32 m), the loggia bay (2.02 m clear) and the main door (2.2 m) are all passable. But the loggia camera (zone K) looked **along** the loggia from its north end: the main door was **out of frame**, and "forward" ran along the gallery. | **Camera framing / control mapping.** There was no blocking geometry. |
| Hard to find the entrances | In the wide shot of the square (E), the gateway is seen edge-on, hidden behind the balcony of the neighbouring house. | No shot showed the gateway, and nothing signalled it. |
| (found while testing) | A terracotta rain spout floated in mid-air in front of the gateway (x 3.2, y 1.8, z 35.1). | A kit bug already noted in M5: `MedinaFacade.Spout` baked each spout's position into **one shared mesh asset**. |

Other checks done: no invisible collider in any doorway (capsule sweeps, see §6), and the NavMesh covers every route (agent radius 0.34 m against the Bey's 0.28 m capsule). Two lane merchant placeholders stood 1.15 m and 0.9 m from the wall. They are now 0.8 m and 0.6 m from it.

## 2. Fixes

- **Zone H (souk gateway)**: filmed from the square, through the arch and down the lane (frame-in-frame). The Bey walks *away* from the camera into the souk, and the merchandise and lanterns are visible from the entrance.
- **Zone K (steps + loggia)**: filmed from the forecourt, on the axis, through the central bay. Climbing the steps leads straight to the main door.
- **New zone E2 (square → souk gateway)**, priority 1: shows the gateway as the Bey walks towards it. Its box overlaps H directly, so there is no E2→E→H flicker.
- **Cloth line** moved from z 11.8 to z 15.2 and raised to 3.5 m. The two carpets are now near the walls (x ±1.5) and a light fouta hangs in the middle (bottom edge ≥ 2.7 m). The *Observer le souk* anchor follows it.
- **Merchant placeholders** moved closer to their shop fronts.
- **Spouts**: the mesh is now built at the origin and placed by its transform (new mesh key `spout_local`). Every spout is back on its own wall.
- Gateway window raised from 5.25 m to 5.85 m so it sits above the new canopy.

## 3. Grand entrance of the souk (`ZitounaSoukBuilder.BuildGrandEntrance`)

Built in the vocabulary of the Medina's own doorways, with no fantasy gate:
- ablaq pilasters (alternating light and kadhal courses) framing the existing ablaq arch and alfiz;
- a **timber canopy on stepped carved corbels under green glazed tiles**, a common feature over doors in Tunis;
- the **entrance sign**: a framed panel of painted Qallaline tiles on the canopy (the emblem of the ceramic trade inside, with **no lettering**), plus the ceramic sellers' painted plate on an iron bracket;
- two wall lanterns on wrought-iron brackets, a warm unshadowed glow at the threshold and a second one inside the lane, so the light pulls the eye in;
- a red mergoum and an indigo kilim hung **flat against the passage walls** (3 cm off, no colliders);
- two large painted jars flanking the arch, outside the 2.4 m passage.

The potted jasmine that stood where the right pilaster now is was removed.

## 4. Entrance of the Great Mosque (`ZitounaMosqueBuilder.BuildMainPortal`)

**Documented and kept as before:** the east facade is the only external facade, with the 1637 arcaded loggia reached by steps; ablaq stonework; re-used antique (spolia) columns.
**Artistic reconstruction (new):** the main door's dressed-stone rectangular alfiz around the ablaq horseshoe arch, a pair of spolia marble columns (rose and grey) carrying the springing, a wide marble threshold slab (3 cm, walkable), a large lantern in the central loggia bay on the axis of the door, and a warm fill light. **No inscription and no sacred decoration.**
The minaret is unchanged: it is still the project's interpretive reconstruction of the **pre-1894** minaret (Hafsid, attested 1438–39). The 1894 minaret is not shown.

## 5. Wayfinding: reusable components (`Assets/_Project/Scripts/Navigation`)

| Component | Role |
|---|---|
| `NavigationCheckpoint` | A volume tested against the player's position (not a physics trigger, so it never affects the NavMesh or the CharacterController). It records the first time it is reached, raises `Reached`, and has `ResetProgress()` for tests. |
| `DestinationMarker` : checkpoint | A major destination with a French name, an aim point (the entrance) and an optional discovery. It is **complete** once the Bey has physically entered it, or once its discovery is already in the journal. |
| `EntranceMarker` : checkpoint | A threshold with an inward axis. `ClearanceReport()` sweeps a capsule (Bey radius + 0.25 m margin each side) through it and measures the narrowest clear width, so a prop dropped into a doorway later is caught. |
| `DirectionalIndicator` | A floating engraved-brass arrow (emissive, transparent for fading) with a parchment label in the game's serif font. It appears only inside its **activation areas** (decision points), fades out within `hideDistance` of the entrance, and **retires for good** once its destination is complete. It bobs gently, glides forward and pulses. The arrow keeps its pointing direction exactly but rolls towards the active camera, so it reads in both high and low shots. The label always faces the camera. |

Installed by `ZitounaNavigation.Install` (called from `ZitounaGameplay`) under `Gameplay/Runtime/Navigation`:
- **Indicator_Souk** "SOUK TRADITIONNEL / et Grande Mosquée Zitouna": shown anywhere in the fountain square, floating 2.4 m in front of the gateway and pointing into it. It fades as the Bey reaches the arch and retires once he is inside the souk.
- **Indicator_Mosque** "GRANDE MOSQUÉE ZITOUNA": shown in the last 7 m of the lane and in the forecourt, pointing up the steps at the main door. It fades on the steps and retires once he is inside the east gallery.
- Destinations `souk` and `mosque`. Entrances `souk.gateway`, `mosque.loggia_bay` and `mosque.main_door`. Checkpoints `medina.square`, `souk.textiles`, `souk.lane_end` and `mosque.courtyard`.

The **autonomous exploration** keeps its single route (no duplicate system). Its stop at the gateway became *L'entrée du souk traditionnel*, and a new stop *Le grand portail de la mosquée* was added (35 stops).

## 6. Test report (actual Play Mode runs, 2026-11-19, after a full rebuild)

| Test | Result |
|---|---|
| **Accessibility routes** (new, *Tools ▸ Test Accessibility Routes*): Route A + Route B walked by the real Bey with a virtual gamepad stick relative to the active camera, i.e. manual controls | **69 passed, 0 failed**: `Screenshots/M6/Gameplay/report.md` |
| Medina playtest (existing: movement, collisions, zones, door, journal, Zitouna zones and steps) | **47 passed, 0 failed** |
| Autonomous exploration (existing, F6) | **35/35 stops reached, 8/8 interactions confirmed**, 0 navigation / collision / interaction problems, 0 console errors or warnings |
| Zitouna prayer hall test (existing, area not modified) | **21 passed, 2 failed**: see below |
| Console during the builds and runs | no error, no warning from the project |

Highlights from the route test:
- **Route A**: Medina entrance → covered souk (past the kilim shop) → square → *arrow shown, in frame, pointing at the gateway (cos 1.000), open line of sight, walkable route starting in its direction* → E2 shot → gateway (H shot, *no carpet between camera and Bey*) → destination `souk` physically reached → arrow retired → Qallaline discovery (interaction OK) → textiles and Zerbiya → brass → woodcraft → forecourt carpet merchant. **No contact with any prop and 0 s stuck on every leg. The Bey was never hidden by a carpet.**
- **Route B**: Medina entrance → square → gateway → lane mouth (*mosque arrow shown and verified the same way*) → foot of the steps → top of the steps (y = 1.21, K shot, arrow faded) → through the main door → destination `mosque` physically reached → arrow retired → courtyard → *Grande Mosquée*, *Salle de prière* and *Ancien minaret* discoveries (all interactions OK, journal 1 → 4).
- Entrance clearance: gateway **2.40 m**, loggia central bay **2.02 m**, main door **2.20 m** (the open door leaves have no colliders; visually they leave about 2.0 m). The 1.06 m test capsule passes freely through all three.

Issues found, not fixed (for your decision):
1. **Prayer hall test, 2 failures (area not touched in this milestone):** "A column stops the player" (the Bey ends at local z 50.9 instead of stopping before the column at z 48.0) and "Player visible in the west hall shot". Both are reproducible on two runs. The column collider is present (capsule r 0.19 m at the expected position): the Bey's capsule **slides around** the round column instead of stopping dead, which is what the test expects. The second failure follows from where he ends up. I left the test unchanged rather than loosen it. Possible answers: a square plinth collider at the column base, or a test that only checks the Bey cannot pass *through* the column.
2. **Gateway corner graze:** on Route B, coming diagonally from the street, the Bey touches the gateway's corner mass for 0.7 s. He keeps walking (0 s stuck).
3. **Autonomous camera note:** once, for 1.5 s, the Bey was out of frame in the forecourt shot J as he left the lane mouth towards the pottery yard, right beside the J camera. This is an existing camera position. The two prayer hall notes (N) are the same as in Milestone 5.

## 7. Screenshots (all from the actual scene)

`Screenshots/M6/Gameplay` (Play Mode, captured during the route test):
1. `01_square_arrow_to_souk.png`: the square with the arrow to the souk
2. `02_souk_grand_entrance.png`: the new souk entrance (E2 shot)
3. `03_bey_entering_souk.png`: the Bey entering the souk (H shot)
4. `04_zerbiya_clear_passage.png` and `04b_forecourt_carpet_merchant.png`: carpet displays with a clear passage
5. `05_mosque_entrance.png`: the mosque entrance with its arrow, from the forecourt
6. `06a_bey_at_mosque_portal.png`, `06_bey_entering_mosque.png` and `06b_prayer_hall.png`: the Bey at the portal and inside the mosque
7. `07_arrow_to_mosque.png`: the mosque arrow seen from the lane

`Screenshots/M6/Review` (editor renders): `QC_Z15_Souk_Grand_Entrance`, `QC_Z16_Mosque_Main_Portal`, `QC_Z17_Mosque_Steps_Axis` and the new E2 / H / K / I camera shots. In edit mode the arrows are drawn at full opacity with unrotated labels; their runtime look is in the gameplay shots.

## 8. Files

New: `Scripts/Navigation/{NavigationCheckpoint,DestinationMarker,EntranceMarker,DirectionalIndicator}.cs`, `Editor/Builders/Zitouna/ZitounaNavigation.cs`, `Scripts/DevTools/AccessibilityRouteDriver.cs`, materials `M_Indicator_Brass` and `M_Indicator_BrassInlay`.
Modified: `ZitounaSoukBuilder.cs` (grand entrance, cloth line, window), `ZitounaMosqueBuilder.cs` (main portal), `ZitounaGameplay.cs` (zones H, K, E2, souk anchor, navigation install), `ZitounaQuarterBuilder.cs` (merchants, QC shots Z15–Z17), `MedinaFacade.cs` (spout fix), `AutonomousExplorationInstaller.cs` (two stops), `MedinaReviewTools.cs` (menu item and trigger commands `refresh`, `routes`, `hall`, `zitouna`).

## 9. Running the tests

**Tools ▸ Portes de Tunisie ▸ Test Accessibility Routes (souk, mosque)**. The report and screenshots go to `Temp/AccessibilityTest`. Keep the Unity window in the foreground: the editor does not tick Play Mode while it is in the background.
