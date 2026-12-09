using UnityEngine;

namespace PortesDeTunisie.Sahara
{
    /// <summary>
    /// Le mât du sommet du Grand Erg : [E] hisse le drapeau tunisien recueilli dans le coffre.
    /// Disponible seulement une fois le drapeau recueilli, et une seule fois (la séquence vit dans <see cref="CinematiqueTresor"/>).
    /// </summary>
    public class HisserDrapeau : Interactable
    {
        public CinematiqueTresor cinematique;

        public override bool CanInteract(PlayerInteractor interactor) =>
            base.CanInteract(interactor) && cinematique != null && cinematique.PeutHisser;

        public override void Interact(PlayerInteractor interactor)
        {
            if (!CanInteract(interactor)) return;
            enabled = false;                       // plus d'invite, plus de second déclenchement
            cinematique.Hisser();
        }
    }
}
