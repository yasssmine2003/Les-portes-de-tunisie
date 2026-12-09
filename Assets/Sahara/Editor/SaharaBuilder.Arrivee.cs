using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace PortesDeTunisie.Sahara.EditorTools
{
    /// <summary>
    /// Arrivée par la porte du désert de Sidi Bou Saïd : un ArrivalPoint « sahara.arrivee » posé sur le point de départ de l'erg
    /// (PlayerSpawn, près de la maison creusée), tourné comme lui. Au premier passage : titre du chapitre III et objectif.
    /// L'identifiant est propre à cette porte : un futur retour (Sahara → Sidi Bou) aura son propre point dans Sidi Bou.
    /// </summary>
    public static partial class SaharaBuilder
    {
        public const string ArriveeDepuisSidiBou = "sahara.arrivee";

        public static string InstallerArrivee()
        {
            var scene = EditorSceneManager.GetActiveScene();
            if (scene.path != ScenePath) scene = EditorSceneManager.OpenScene(ScenePath);
            var racine = GameObject.Find("SAHARA_GrandErg_Douz")?.transform;
            var jeu = racine != null ? racine.Find("Gameplay") : null;
            var spawn = jeu != null ? jeu.Find("PlayerSpawn") : null;
            if (spawn == null) return "ÉCHEC : PlayerSpawn introuvable dans le Sahara";

            // anciennes portes du retour (abandonnées) : on les retire
            foreach (var n in new[] { "PortesDuRetour" }) { var o = jeu.Find(n); if (o != null) Object.DestroyImmediate(o.gameObject); }
            var camsR = Object.FindAnyObjectByType<CameraDirector>()?.transform.parent;
            if (camsR != null) foreach (var n in new[] { "RetourA_TroisQuarts", "RetourA_Seuil", "RetourB_TroisQuarts", "RetourB_Seuil" }) { var o = camsR.Find(n); if (o != null) Object.DestroyImmediate(o.gameObject); }
            Physics.SyncTransforms();
            var ancien = jeu.Find("PointDArrivee_PorteDuDesert"); if (ancien != null) Object.DestroyImmediate(ancien.gameObject);
            var go = new GameObject("PointDArrivee_PorteDuDesert");
            go.transform.SetParent(jeu, false);
            var fwd = Vector3.ProjectOnPlane(spawn.forward, Vector3.up).normalized;
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            var face = Quaternion.LookRotation(fwd);

            // posé au sol, à l'écart de tout obstacle (capsule du voyageur)
            Vector3 AuSol(Vector3 p)
            {
                for (int k = 0; k < 24; k++)
                {
                    var q = p + Quaternion.Euler(0, k * 47f, 0) * Vector3.forward * (k * 0.6f);
                    // le voyageur lui-même (posé sur le spawn) ne compte pas
                    var hits = Physics.RaycastAll(q + Vector3.up * 50f, Vector3.down, 200f, ~0, QueryTriggerInteraction.Ignore);
                    System.Array.Sort(hits, (x, y) => x.distance.CompareTo(y.distance));
                    foreach (var h in hits)
                    {
                        if (h.collider.GetComponentInParent<PlayerMotor>() != null) continue;
                        var c = h.point + Vector3.up * 0.06f;
                        bool libre = true;
                        foreach (var o in Physics.OverlapCapsule(c + Vector3.up * 0.45f, c + Vector3.up * 1.5f, 0.38f, ~0, QueryTriggerInteraction.Ignore))
                            if (o.GetComponentInParent<PlayerMotor>() == null) { libre = false; break; }
                        if (libre) return c;
                        break;
                    }
                }
                return p;
            }
            var depart = AuSol(spawn.position);
            var seuil = AuSol(depart - fwd * 2.5f);   // il entre dans le champ en marchant
            go.transform.SetPositionAndRotation(seuil, face);
            var ap = go.AddComponent<ArrivalPoint>();
            ap.arrivalId = ArriveeDepuisSidiBou;
            ap.threshold = new GameObject("Seuil").transform; ap.threshold.SetParent(go.transform, false);
            ap.threshold.SetPositionAndRotation(seuil, face);
            ap.firstSteps = new GameObject("PremiersPas").transform; ap.firstSteps.SetParent(go.transform, false);
            ap.firstSteps.SetPositionAndRotation(AuSol(depart + fwd * 1.5f), face);
            ap.leafLeft = ap.leafRight = null;
            // plan 1 : face au voyageur qui s'avance dans le sable ; plan 2 : l'erg qui s'ouvre devant lui, la caméra s'élève
            var cams = Object.FindAnyObjectByType<CameraDirector>()?.transform.parent ?? jeu;
            foreach (var n in new[] { "Arrivee_Desert_Face", "Arrivee_Desert_Erg" }) { var o = cams.Find(n); if (o) Object.DestroyImmediate(o.gameObject); }
            var droite = Vector3.Cross(Vector3.up, fwd);
            Vector3 Haut(Vector3 p, float h) { if (Physics.Raycast(p + Vector3.up * 60f, Vector3.down, out var hh, 120f, ~0, QueryTriggerInteraction.Ignore)) p.y = Mathf.Max(p.y, hh.point.y + h); return p; }
            var pFace = Haut(depart + fwd * 4.5f + droite * 1.3f + Vector3.up * 1.5f, 1.3f);
            ap.camDoor = CamFixe(cams, "Arrivee_Desert_Face", pFace, depart + Vector3.up * 1.0f, 42f, 0);
            var pErg = Haut(seuil - fwd * 3.5f + droite * 0.8f + Vector3.up * 2.4f, 2.0f);
            ap.camVillage = CamFixe(cams, "Arrivee_Desert_Erg", pErg, seuil + fwd * 60f + Vector3.up * 3f, 50f, 0);
            ap.villageEnd = new GameObject("FinDuPlanErg").transform; ap.villageEnd.SetParent(go.transform, false);
            var pFin = Haut(depart - fwd * 1.5f + Vector3.up * 6.5f, 5f);
            ap.villageEnd.SetPositionAndRotation(pFin, Quaternion.LookRotation(depart + fwd * 90f + Vector3.up * 2f - pFin));
            ap.doorShot = 2.8f; ap.villageShot = 3.6f;
            ap.chapterFlag = "chapitre.sahara.debut";
            ap.titleFr = "LE SAHARA — LE GRAND ERG ORIENTAL";
            ap.titleAr = "";
            ap.subtitle = "Chapitre III";
            ap.chapterEntry = AssetDatabase.LoadAssetAtPath<DiscoveryData>("Assets/Sahara/Data/Tresor/DISC_SA_Recit.asset");   // la chasse au trésor
            ap.objectiveText = Objectifs[0];
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return $"arrivée Sahara « {ArriveeDepuisSidiBou} » en ({seuil.x:0.0}, {seuil.y:0.0}, {seuil.z:0.0}), cap {face.eulerAngles.y:0}°";
        }
    }
}
