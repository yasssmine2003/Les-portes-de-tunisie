using System.Collections;
using UnityEngine;

namespace PortesDeTunisie.SidiBou
{
    /// <summary>À l'arrivée dans la scène : si le voyageur a acheté un mechmoum, il le porte toujours derrière l'oreille.</summary>
    public class MechmoumPorte : MonoBehaviour
    {
        public GameObject modele;
        IEnumerator Start()
        {
            yield return null; yield return null;   // le joueur est placé par le point d'arrivée
            if (!SaveSystem.HasFlag(AchatAuVendeur.DrapeauMechmoum)) yield break;
            var m = FindAnyObjectByType<PlayerMotor>();
            if (m != null) AchatAuVendeur.AccrocherALOreille(m, modele);
        }
    }
}
