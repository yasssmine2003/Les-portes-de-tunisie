using System.Collections.Generic;
using UnityEngine;

namespace PortesDeTunisie
{
    public enum MapIconKind { Landmark, Mosque, Souk, Challenge, QuestGiver, Messenger, Door }

    /// <summary>
    /// Repère affiché sur le plan (mini-carte et vue agrandie). Les défis prennent la couleur de leur état ;
    /// le messager n'apparaît que pendant sa course, tant qu'on ne l'a pas perdu.
    /// Un repère avec un point de voyage permet le voyage rapide dès que sa zone a été explorée.
    /// </summary>
    public class MinimapIcon : MonoBehaviour
    {
        static readonly List<MinimapIcon> _all = new();
        public static IReadOnlyList<MinimapIcon> All => _all;

        public MapIconKind kind = MapIconKind.Landmark;
        public string label;
        [Tooltip("Où le voyage rapide dépose le joueur (vide : pas de voyage).")]
        public Transform travelPoint;
        [Tooltip("Défi représenté (couleur selon l'état).")]
        public ChallengeStation station;
        [Tooltip("Messager : visible seulement pendant sa course.")]
        public MessengerChallenge messengerRun;
        [Tooltip("Objectif proposé quand tous les fragments sont réunis (la Porte de la Mer).")]
        public bool finalObjective;

        public Vector3 TravelPosition => (travelPoint != null ? travelPoint : transform).position;
        public bool CanTravel => travelPoint != null;

        public bool Visible
        {
            get
            {
                if (kind == MapIconKind.Messenger) return messengerRun != null && messengerRun.IsRunning && !messengerRun.Lost;
                return isActiveAndEnabled;
            }
        }

        public ChallengeState? ChallengeStateNow =>
            station != null && station.Data != null && ChallengeManager.Instance != null ? ChallengeManager.Instance.State(station.Data) : null;

        void OnEnable() => _all.Add(this);
        void OnDisable() => _all.Remove(this);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => _all.Clear();
    }
}
