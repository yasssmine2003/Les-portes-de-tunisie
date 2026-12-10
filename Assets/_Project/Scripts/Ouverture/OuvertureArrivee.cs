using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PortesDeTunisie
{
    /// <summary>
    /// Fin de l'ouverture : dans la médina (la vraie scène, le vrai voyageur), un plan qui descend doucement vers le voyageur
    /// pendant que le voile de lumière se lève, puis la caméra de jeu reprend (fondu Cinemachine) et le voyageur la main.
    /// Créé par <see cref="OuvertureCinematique"/> juste avant le chargement ; se détruit ensuite.
    /// </summary>
    public class OuvertureArrivee : MonoBehaviour
    {
        string _scene;
        public static bool Playing { get; private set; }

        public static void Preparer(string scene)
        {
            var go = new GameObject("~OuvertureArrivee");
            DontDestroyOnLoad(go);
            go.AddComponent<OuvertureArrivee>()._scene = scene;
        }

        void OnEnable() => SceneManager.sceneLoaded += Chargee;
        void OnDisable() { SceneManager.sceneLoaded -= Chargee; Playing = false; }

        void Chargee(Scene s, LoadSceneMode m)
        {
            if (s.name != _scene) return;
            SceneManager.sceneLoaded -= Chargee;
            StartCoroutine(Arrivee());
        }

        static float Doux(float x) { x = Mathf.Clamp01(x); return x * x * (3f - 2f * x); }

        IEnumerator Arrivee()
        {
            yield return null;   // les Start de la scène ont tourné
            var motor = FindAnyObjectByType<PlayerMotor>();
            var dir = CameraDirector.Instance;
            if (motor == null || dir == null) { Destroy(gameObject); yield break; }
            Playing = true;
            GameState.Lock();
            motor.SetExternalControl(true, true);

            var f = motor.transform.forward; f.y = 0; f = f.sqrMagnitude > 0.01f ? f.normalized : Vector3.forward;
            Vector3 cible = motor.transform.position + Vector3.up * 1.25f + f * 2.5f;
            Vector3 Libre(Vector3 voulu)
            {
                var d = voulu - cible;
                return Physics.SphereCast(cible, 0.25f, d.normalized, out var h, d.magnitude, ~0, QueryTriggerInteraction.Ignore) ? cible + d.normalized * Mathf.Max(0.5f, h.distance - 0.3f) : voulu;
            }
            Vector3 p0 = Libre(motor.transform.position - f * 7f + Vector3.up * 5.5f);
            Vector3 p1 = Libre(motor.transform.position - f * 4.2f + Vector3.up * 2.3f);

            var cm = new GameObject("CM_Ouverture_Arrivee").AddComponent<CinemachineCamera>();
            var lens = cm.Lens; lens.FieldOfView = 50f; lens.NearClipPlane = 0.1f; cm.Lens = lens;
            cm.transform.SetPositionAndRotation(p0, Quaternion.LookRotation(cible - p0));
            dir.PushOverride(cm);

            // la descente, pendant que le voile se lève
            const float duree = 7f;
            for (float t = 0; t < duree; t += Time.deltaTime)
            {
                float u = Doux(t / duree);
                var p = Vector3.Lerp(p0, p1, u);
                cm.transform.SetPositionAndRotation(p, Quaternion.LookRotation(cible - p));
                yield return null;
            }
            // la caméra de jeu reprend (fondu du CinemachineBrain), puis le voyageur
            dir.PopOverride(cm);
            var brain = Camera.main != null ? Camera.main.GetComponent<CinemachineBrain>() : null;
            float blend = brain != null ? Mathf.Clamp(brain.DefaultBlend.Time, 0.5f, 3f) : 1.5f;
            for (float t = 0; t < blend; t += Time.deltaTime) yield return null;
            motor.SetExternalControl(false);
            GameState.Unlock();
            Playing = false;
            Destroy(cm.gameObject, 0.1f);
            Destroy(gameObject, 0.2f);
        }
    }
}
