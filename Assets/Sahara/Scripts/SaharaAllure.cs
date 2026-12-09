using UnityEngine;
using UnityEngine.InputSystem;

namespace PortesDeTunisie.Sahara
{
    /// <summary>
    /// L'allure du désert : l'erg est immense, la touche V bascule une course de voyage
    /// bien plus rapide quand on tient Maj. Seule la vitesse de course du voyageur est relevée, au moment du jeu
    /// (le préfab n'est pas touché) ; la cadence de l'animation suit pour que les pieds ne glissent pas.
    /// Désactivée pendant les scènes bloquées (cinématiques, lectures) ; le choix est retenu d'une partie à l'autre.
    /// </summary>
    public class SaharaAllure : MonoBehaviour
    {
        public float vitesseVoyage = 6.5f;              // m/s, Maj tenue, allure du désert active
        const float CadenceMax = 2.78f * 1.35f;         // au-delà, l'animation de course est accélérée d'autant
        const string Cle = "sahara.allure";

        PlayerMotor _motor; Animator _anim; float _course0; bool _actif;

        void Start()
        {
            _motor = FindAnyObjectByType<PlayerMotor>();
            if (_motor == null) { enabled = false; return; }
            _anim = _motor.GetComponentInChildren<Animator>();
            _course0 = _motor.hurrySpeed;
            Basculer(PlayerPrefs.GetInt(Cle, 0) == 1, false);
        }

        void Basculer(bool on, bool annoncer)
        {
            _actif = on;
            PlayerPrefs.SetInt(Cle, on ? 1 : 0);
            var toast = annoncer ? FindAnyObjectByType<ToastView>() : null;
            if (toast != null)
                toast.Enqueue(on ? "ALLURE DU DÉSERT" : "ALLURE NORMALE",
                    on ? "Maj : course de voyage rapide  ·  [V] pour revenir" : "Maj : course habituelle  ·  [V] allure du désert");
        }

        void Update()
        {
            if (_motor == null) return;
            bool libre = !GameState.GameplayLocked;
            if (libre && Keyboard.current != null && Keyboard.current.vKey.wasPressedThisFrame) Basculer(!_actif, true);
            _motor.hurrySpeed = _actif && libre ? vitesseVoyage : _course0;
        }

        void LateUpdate()
        {
            if (_anim == null) return;
            float v = _motor.CurrentSpeed;
            _anim.speed = _actif && v > CadenceMax ? v / CadenceMax : 1f;
        }

        void OnDisable()
        {
            if (_motor != null) _motor.hurrySpeed = _course0 > 0 ? _course0 : _motor.hurrySpeed;
            if (_anim != null) _anim.speed = 1f;
        }
    }
}
