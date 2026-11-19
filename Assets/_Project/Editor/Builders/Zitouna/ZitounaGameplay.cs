using UnityEditor;
using UnityEngine;
using static PortesDeTunisie.EditorTools.ZitounaLayout;

namespace PortesDeTunisie.EditorTools
{
    /// <summary>
    /// Playable layer of the Zitouna quarter, installed by MedinaGameplayInstaller (same idempotent rules: everything
    /// lives under Gameplay/Runtime and _Cameras/Gameplay, which the installer rebuilds).
    /// Camera zones reveal the lane, the mosque's facade and minaret, the loggia, the courtyard and the prayer hall; five discoveries
    /// feed the journal. Historical notes are limited to documented facts; game adaptations are stated as such.
    /// </summary>
    public static class ZitounaGameplay
    {
        const string DataFolder = "Assets/_Project/ScriptableObjects/Discoveries";

        public static void Install(Transform root, Transform runtime, Transform gcams)
        {
            if (root.Find($"Environment/{ZitounaQuarterBuilder.RootName}") == null) return; // quarter not built in this scene
            float py = PlatformY;
            void Zone(string name, Vector3 centre, Vector3 size, Vector3 cam, Vector3 look, float fov) =>
                MedinaGameplayInstaller.Zone(gcams, name, W(centre), WSize(size), 0, W(cam), W(look), fov);

            // ---- camera zones (local coordinates of the quarter, see ZitounaLayout)
            // Milestone 6: the gateway shot is filmed from the square, through the arch, down the lane (frame in frame): the
            // player walks away from the camera into the souk. The former reverse shot (camera at z 12.2 looking back) sat
            // 0.4 m behind the carpets of the cloth line, which filled the screen as soon as the Bey entered the souk, and
            // turned "forward" into "back to the square" once the held camera reference was released.
            Zone("H_Zitouna_Gateway", new Vector3(0, 2, 5.6f), new Vector3(4.6f, 4.6f, 11.4f), new Vector3(0.55f, 3.0f, -3.4f), new Vector3(-0.2f, 1.4f, 9.0f), 50f);
            Zone("I_Zitouna_Lane", new Vector3(0, 2, 17.3f), new Vector3(4.6f, 4.6f, 12.6f), new Vector3(-1.35f, 2.3f, 9.6f), new Vector3(0.5f, 1.7f, 26f), 50f);
            Zone("J_Zitouna_Forecourt", new Vector3(0, 2, 27.6f), new Vector3(17.2f, 4.6f, 8.4f), new Vector3(-5.6f, 1.0f, 24.3f), new Vector3(2.5f, 7.0f, 37.5f), 58f);
            // Milestone 6: steps and loggia filmed from the forecourt, on the axis, through the central bay of the arcade towards
            // the main door: climbing the steps moves the Bey away from the camera, straight into the mosque. The former shot looked
            // along the loggia from its north end: the main door was out of frame and "forward" ran along the gallery.
            Zone("K_Zitouna_Loggia", new Vector3(0, 2, 34.9f), new Vector3(17.2f, 4.6f, 6.6f), new Vector3(0.75f, py + 2.25f, 29.4f), new Vector3(0f, py + 1.5f, 38.6f), 50f);
            // Milestone 6: the gateway, seen edge-on in the wide shot of the square, gets its own shot as the Bey walks towards it
            MedinaGameplayInstaller.Zone(gcams, "E2_Square_SoukGateway", new Vector3(3.15f, 2f, 34.4f), new Vector3(3.7f, 4f, 5.6f), 1, new Vector3(-3.0f, 2.6f, 38.6f), new Vector3(4.6f, 2.1f, 34.0f), 52f);
            Zone("L_Zitouna_Courtyard_East", new Vector3(0, py + 1.8f, 46.9f), new Vector3(27.2f, 4.6f, 17.6f), new Vector3(-8.0f, py + 3.2f, 40.4f), new Vector3(5.0f, py + 6.0f, 62.0f), 56f); // raised 1 m: at py + 2.2 an east-gallery column hid the courtyard centre
            Zone("M_Zitouna_Courtyard_West", new Vector3(0, py + 1.8f, 62.4f), new Vector3(27.2f, 4.6f, 13.4f), new Vector3(8.2f, py + 2.0f, 63.6f), new Vector3(-11.5f, py + 5.5f, 52.0f), 55f);
            // prayer hall (x -26.5..-14.3 inside; the zones start in the door reveals): two diagonal shots through the
            // forest of columns, each filmed from the far end of the hall, kept under the springing of the arches
            Zone("N_Zitouna_PrayerHall_East", new Vector3(-20.1f, py + 1.8f, (EastWallZ1 + DomeZ) / 2), new Vector3(12.8f, 4.6f, DomeZ - EastWallZ1), new Vector3(-15.0f, py + 2.8f, 66.5f), new Vector3(-21.5f, py + 1.2f, 44.0f), 58f);
            Zone("O_Zitouna_PrayerHall_West", new Vector3(-20.1f, py + 1.8f, (DomeZ + WestWallZ) / 2), new Vector3(12.8f, 4.6f, WestWallZ - DomeZ), new Vector3(-15.0f, py + 2.8f, 40.6f), new Vector3(-21.5f, py + 1.2f, 63.0f), 58f);

            // ---- discoveries
            var d = BuildData();
            void Disc(string name, DiscoveryData data, string prompt, Vector3 point, Vector3 anchor, Vector3 cam, Vector3 look, float fov, float range)
            {
                var c = MedinaGameplayInstaller.CloseUp(gcams, "Closeup_" + name, W(cam), W(look), fov);
                MedinaGameplayInstaller.Discovery(runtime, "Discovery_" + name, data, prompt, W(point), W(anchor), c, range);
            }
            Disc("Zitouna_Ceramics", d.ceramics, "Observer les céramiques", new Vector3(-0.95f, 0, 5.0f), new Vector3(-2.3f, 1.7f, 5.0f), new Vector3(0.9f, 1.55f, 3.6f), new Vector3(-2.6f, 1.45f, 5.3f), 44f, 1.9f);
            Disc("Zitouna_Souks", d.souks, "Observer le souk", new Vector3(0.4f, 0, 12.0f), new Vector3(0f, 2.9f, 14.6f), new Vector3(1.4f, 2.5f, 20.6f), new Vector3(-0.6f, 1.6f, 9.0f), 50f, 1.8f);
            Disc("Zitouna_Mosque", d.mosque, "Contempler la Grande Mosquée", new Vector3(-6.4f, py, DomeZ), new Vector3(-9.5f, py + 3.2f, DomeZ), new Vector3(-2.4f, py + 1.0f, 49.6f), new Vector3(-11.5f, py + 7.6f, DomeZ), 54f, 2.6f);
            Disc("Zitouna_PrayerHall", d.hall, "Observer la salle de prière", new Vector3(-18.5f, py, DomeZ), new Vector3(-20.4f, py + 2.4f, DomeZ), new Vector3(-14.8f, py + 1.6f, DomeZ - 1.6f), new Vector3(-26.5f, py + 2.2f, DomeZ + 0.8f), 55f, 2.2f);
            Disc("Zitouna_Minaret", d.minaret, "Observer le minaret", new Vector3(7.6f, py, 62.0f), new Vector3(9.6f, py + 3.0f, 64.4f), new Vector3(1.2f, py + 1.2f, 54.8f), new Vector3(12.6f, 21f, 67.6f), 55f, 2.2f);

            // ---- Milestone 6: wayfinding (destination and entrance markers, directional arrows)
            ZitounaNavigation.Install(runtime, d.souks, d.mosque);
        }

        // ================================================================== journal data
        // Writers may edit these assets: existing assets are kept.
        static (DiscoveryData mosque, DiscoveryData ceramics, DiscoveryData souks, DiscoveryData minaret, DiscoveryData hall) BuildData()
        {
            MedinaAssetUtil.EnsureFolder(DataFolder);
            DiscoveryData Make(string file, System.Action<DiscoveryData> fill)
            {
                string path = $"{DataFolder}/{file}.asset";
                var a = AssetDatabase.LoadAssetAtPath<DiscoveryData>(path);
                if (a == null) { a = ScriptableObject.CreateInstance<DiscoveryData>(); fill(a); AssetDatabase.CreateAsset(a, path); }
                return a;
            }
            var mosque = Make("DISC_Zitouna_Mosque", x =>
            {
                x.id = "zitouna.mosque"; x.category = "Architecture"; x.title = "La Grande Mosquée Zitouna";
                x.inscription = ""; x.inscriptionIsFictional = false;
                x.narrative = "Au sortir du souk, la cour s'ouvre d'un coup sur la lumière. Les dalles de marbre, usées par les pas, renvoient le soleil ; sous la galerie, la coupole côtelée signale l'entrée de la grande salle de prière. Ici, la rumeur des marchands s'éteint.";
                x.historicalNote = "La Zitouna est la plus grande et la plus ancienne mosquée de la médina de Tunis ; selon les sources, sa fondation remonte à la fin du VIIe ou au début du VIIIe siècle. Sa salle de prière hypostyle, reconstruite à l'époque aghlabide au IXe siècle, repose sur environ 160 colonnes antiques remployées, provenant pour la plupart, probablement, des ruines de Carthage. La coupole qui marque l'entrée de la nef centrale, la Qubbat al-Bahw, date de 991. La galerie à arcades de la façade orientale, seule façade extérieure de la mosquée, fut ajoutée en 1637. La mosquée fut aussi, pendant des siècles, un grand centre d'enseignement.\n\nDans le jeu : monument représenté à échelle réduite.";
            });
            var minaret = Make("DISC_Zitouna_Minaret", x =>
            {
                x.id = "zitouna.minaret"; x.category = "Architecture"; x.title = "L'ancien minaret";
                x.inscription = ""; x.inscriptionIsFictional = false;
                x.narrative = "La tour blanche domine l'angle de la cour. Tout en haut, au-dessus de la galerie à arcades, la petite lanterne porte trois boules de cuivre qui accrochent le soleil de l'après-midi.";
                x.historicalNote = "Le minaret que l'on voit aujourd'hui, haut d'environ 43 mètres, n'a été élevé qu'en 1894 ; son décor imite celui du minaret almohade de la mosquée de la Kasbah. Au XVIIIe siècle, la mosquée possédait un minaret plus ancien, attesté sous les Hafsides en 1438-1439 et connu surtout par d'anciennes photographies : une tour cubique couronnée d'une galerie à arcades et d'une lanterne polygonale. Une autre source le date de 1652, sous Hammouda Pacha.\n\nDans le jeu : restitution interprétative de cet ancien minaret ; ses proportions et ses détails ne sont pas documentés avec précision.";
            });
            var ceramics = Make("DISC_Zitouna_Ceramics", x =>
            {
                x.id = "zitouna.ceramics"; x.category = "Artisanat"; x.title = "Les céramiques de Qallaline";
                x.inscription = ""; x.inscriptionIsFictional = false;
                x.narrative = "Le marchand a accroché ses plus belles assiettes au fond de l'échoppe : rosaces, étoiles à huit branches, tulipes jaunes et vertes. Chaque pièce est peinte à la main, et aucune n'est tout à fait semblable à sa voisine.";
                x.historicalNote = "Les carreaux de céramique peints sous glaçure de Tunis portent le nom du quartier de Qallaline, où ils étaient surtout fabriqués. Leur production, peut-être commencée dès le XVIe siècle, atteignit son apogée aux XVIIe et XVIIIe siècles, avant de décliner au XIXe. Leur palette, dominée par le bleu, le vert et un jaune ocre, les distingue des carreaux ottomans de la même époque. Ils ornaient palais, demeures et mosquées et furent exportés jusqu'en Algérie, en Libye et en Égypte. Les mêmes ateliers produisaient aussi des vases, des jarres, des cruches et des lampes.\n\nDans le jeu : les motifs sont des créations originales inspirées de ces traditions, et la présence de boutiques de céramique à côté de la Zitouna est une adaptation.";
            });
            var souks = Make("DISC_Zitouna_Souks", x =>
            {
                x.id = "zitouna.souks"; x.category = "Histoire"; x.title = "Les souks autour de la Zitouna";
                x.inscription = ""; x.inscriptionIsFictional = false;
                x.narrative = "Sous la voûte, chaque échoppe a son métier : ici la céramique, là les étoffes, plus loin le cuivre et le bois. Assis sur leur estrade, les marchands saluent les passants sans se lever.";
                x.historicalNote = "Les souks de Tunis se sont organisés autour de la Grande Mosquée, pour la plupart à l'époque hafside, à partir du XIIIe siècle. Chaque souk réunissait un même métier : les parfumeurs au souk el-Attarine, fondé vers 1240 juste derrière la mosquée, les marchands d'étoffes au souk el-Kmach, le long de sa façade ouest, les fabricants de chéchias au souk ech-Chaouachine. Les métiers jugés les plus nobles se tenaient près de la mosquée ; les activités polluantes, comme la teinturerie, en étaient tenues à l'écart.";
            });
            var hall = Make("DISC_Zitouna_PrayerHall", x =>
            {
                x.id = "zitouna.prayerhall"; x.category = "Architecture"; x.title = "La salle de prière";
                x.inscription = ""; x.inscriptionIsFictional = false;
                x.narrative = "Passé le seuil, le soleil de la cour reste derrière soi. Les nattes de jonc étouffent les pas ; entre les colonnes de marbre, chacune d'une teinte différente, les arcs se répètent jusqu'au mur du fond, sous le plafond de bois sombre qui garde la fraîcheur.";
                x.historicalNote = "La salle de prière de la Zitouna est une salle hypostyle, reconstruite à l'époque aghlabide au IXe siècle. Ses arcs outrepassés, perpendiculaires au mur de la qibla, reposent sur environ 160 colonnes antiques remployées, provenant pour la plupart, probablement, des ruines de Carthage : leurs fûts et leurs chapiteaux ne sont donc pas tous semblables. La nef centrale, plus large que les autres, s'ouvre sur la cour sous la coupole Qubbat al-Bahw (991). Un plafond de bois couvre l'ensemble.\n\nDans le jeu : salle représentée à échelle réduite (9 nefs sur 4 travées). Le mihrab et la coupole qui le précède ne sont pas représentés, et aucun décor sacré n'a été inventé.";
            });
            AssetDatabase.SaveAssets();
            return (mosque, ceramics, souks, minaret, hall);
        }
    }
}
