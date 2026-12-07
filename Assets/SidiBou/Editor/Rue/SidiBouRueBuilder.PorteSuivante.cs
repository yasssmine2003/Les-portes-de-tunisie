using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using PortesDeTunisie.EditorTools;
using A = PortesDeTunisie.SidiBou.EditorTools.ArchiSB;
using M = PortesDeTunisie.SidiBou.EditorTools.MateriauxSB;

namespace PortesDeTunisie.SidiBou.EditorTools
{
    /// <summary>
    /// La porte du chapitre suivant (jalon « gameplay Sidi Bou », phase 3) : au bout de la terrasse panoramique, dans le parapet
    /// sud, un portail de chaux sous arc outrepassé ferme l'escalier qui descend à flanc de falaise. Identité distincte de la porte
    /// de Tunis (bleue, cintrée, ouverte sur la lumière de la médina, en bas de la rue) : vantaux de planches vertes rongées par le
    /// sel, cadre de pierre, barre de fer et cadenas. Elle reste close : pas de destination, pas de condition, seulement un
    /// examen (SealedDoor) qui dit au voyageur que ce chemin s'ouvrira plus tard. Identifiant : « porte.sidibou.suivante ».
    /// </summary>
    public static partial class SidiBouRueBuilder
    {
        public const string PorteSuivanteId = "porte.sidibou.suivante";
        const float XPorteCrique = 35.4f, AvancePorteCrique = 0.45f;

        /// <summary>Le portail (géométrie), posé contre le parapet sud de la terrasse panoramique.</summary>
        static void PorteDeLaCrique()
        {
            var f = FacadeLibre("Portail_DeLaCrique", new Vector3(XPorteCrique, YE, ZT0 + AvancePorteCrique), Vector3.back, 2.7f);
            var porte = new PorteSB { Id = "DeLaCrique", Largeur = 1.3f, Naissance = 2.0f, Outre = 0.22f, Cadre = CadrePorte.PierreColonnettes,
                                      Vantail = "M_SB_VertPorte", Motif = MotifClous.Planches, DeuxAnneaux = false, Tableau = 0.3f, RayonClou = 0.015f };
            Batir(f, "crique", new List<A.Ouverture> { porte.Ouverture(0f) },
                new OptionsMur { y0 = -0.05f, H = 3.4f, prof = AvancePorteCrique, chaux = "M_SB_ChauxChaude", angleG = true, angleD = true, dos = true });
            var p = PortesSB.Construire(f.t, porte); p.transform.localPosition = Vector3.zero;

            // la barre de fer en travers des vantaux, ses deux pattes scellées dans les tableaux, le cadenas au milieu
            var g = new GeoSB(1);
            float zb = porte.Tableau - 0.14f, yb = 1.08f, lb = porte.Largeur + 0.06f;
            g.Bloc(0, new Vector3(0, yb, zb), new Vector3(lb, 0.055f, 0.03f), 0.006f, Quaternion.identity);
            foreach (var s in new[] { -1f, 1f })
                g.Bloc(0, new Vector3(s * (porte.Largeur / 2f - 0.02f), yb, zb + 0.02f), new Vector3(0.05f, 0.11f, 0.07f), 0.005f, Quaternion.identity);
            g.Tore(0, 0.032f, 0.007f, Matrix4x4.TRS(new Vector3(0.04f, yb - 0.02f, zb - 0.025f), Quaternion.Euler(0, 90, 0), Vector3.one), 14, 5);
            g.Bloc(0, new Vector3(0.04f, yb - 0.085f, zb - 0.025f), new Vector3(0.075f, 0.075f, 0.03f), 0.008f, Quaternion.identity);
            g.VersObjet("Barre_Cadenas", f.t, "crique_barre", new[] { M.Get("M_SB_FerNoir") });
            Reperes["PorteCrique"] = p.transform;
            Reperes["PortailCrique"] = f.t;
        }

        /// <summary>L'examen de la porte scellée (gameplay) et son entrée de carnet.</summary>
        static void PorteDeLaCriqueGameplay(Transform cams)
        {
            if (!Reperes.TryGetValue("PorteCrique", out var porte) || !Reperes.TryGetValue("PortailCrique", out var portail)) { Rapport.AppendLine("Porte de la crique absente."); return; }
            var journal = Object.FindAnyObjectByType<DiscoveryJournal>();
            var d = Decouverte("DISC_SB_PorteCrique", "sidibou.portecrique", "La porte de la crique", "Passage",
                "", false,
                "Au bout de la terrasse, un portail de chaux ferme l'escalier qui descend à flanc de falaise. Ses planches vertes sont rongées par le sel ; une barre de fer et un cadenas les tiennent closes. Ce n'est pas la porte de Tunis : celle-ci ouvre sur un autre chemin, que tu ne peux pas encore prendre.",
                "Porte de fiction : elle annonce une suite de l'aventure. Les escaliers taillés dans la falaise, entre le village et les criques des pêcheurs, sont une reconstitution.");
            if (journal != null && !journal.catalogue.Contains(d)) { journal.catalogue.Add(d); EditorUtility.SetDirty(journal); }

            Vector3 W(float x, float y, float z) => portail.TransformPoint(new Vector3(x, y, z));
            var go = Groupe("PorteSuivante_DeLaCrique", _jeu); go.position = W(0, 0, -0.75f);
            var sd = go.gameObject.AddComponent<SealedDoor>();
            sd.doorId = PorteSuivanteId;
            sd.prompt = "Examiner la porte de la crique";
            sd.message = "La barre de fer ne bouge pas, le cadenas est mangé de rouille. Au-delà, un escalier descend vers la mer… Ce chemin-là s'ouvrira plus tard.";
            sd.discovery = d;
            sd.range = 2.0f; sd.maxFacingAngle = 75f;
            var a = Groupe("Invite", go); a.position = W(0, 2.15f, -0.2f);
            sd.promptAnchor = a;
            var vantail = porte.GetComponentsInChildren<Transform>(true);
            foreach (var t in vantail) if (t.name.Contains("vantail") || t.name.StartsWith("Vantail")) { sd.leafLeft = t; break; }
            var src = go.gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false; src.spatialBlend = 0.8f; src.minDistance = 2f; src.maxDistance = 20f; src.rolloffMode = AudioRolloffMode.Linear;
            sd.source = src;
            AudioPortes.Ensure();
            sd.rattle = AudioPortes.Load("DOOR_Cliquetis");

            // le repère historique de la suite du chemin suit la porte
            var vieux = _jeu.Find("NextDoorSpot"); if (vieux) Object.DestroyImmediate(vieux.gameObject);
            Groupe("NextDoorSpot", _jeu, W(0, 0, -0.75f), Quaternion.LookRotation(Vector3.back));

            var qc = cams.Find("_QC");
            if (qc != null)
            {
                CamFixe(qc, "QC_42_PorteDeLaCrique", W(1.6f, 1.6f, -4.2f), W(0, 1.5f, 0), 52f, -10);
                CamFixe(qc, "QC_43_PorteDeLaCrique_Terrasse", new Vector3(30.5f, YE + 1.75f, 55.5f), W(0, 1.4f, 0), 55f, -10);
            }
        }
    }
}
