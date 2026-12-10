using System;
using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>Tenues régionales du voyageur : une par chapitre.</summary>
    public enum TravellerOutfitId
    {
        /// <summary>Tenue d'origine (qmajja, sedria, sarouel, hzam, chéchia, balgha) : celle de Sidi Bou Saïd, jamais modifiée.</summary>
        SidiBou = 0,
        /// <summary>Médina de Tunis : jebba arbi ivoire brodée, souriya, sarouel, chéchia rouge, balgha.</summary>
        Medina = 1,
        /// <summary>Sahara (Douz, Nefzaoua) : gandoura de laine sable, chèche, hzam tissé, na'l de cuir, besace.</summary>
        Sahara = 2,
    }

    /// <summary>
    /// Bibliothèque des tenues du voyageur (seul endroit où l'on choisit la tenue de chaque chapitre).
    /// Chaque tenue est un jeu de maillages habillés sur LE MÊME squelette que le voyageur (même corps MPFB, mêmes os
    /// Mixamo) : à l'équipement, les maillages sont reliés aux os du personnage déjà animé, rien d'autre ne change.
    /// La tenue <see cref="TravellerOutfitId.SidiBou"/> n'a pas de pièces : ce sont les maillages d'origine du modèle.
    /// Remplie par l'éditeur (TravellerOutfitImporter, commande « tenues »).
    /// </summary>
    public class TravellerOutfitLibrary : ScriptableObject
    {
        [Serializable]
        public class Part
        {
            public string name;
            public Mesh mesh;
            public Material[] materials;
            public string rootBone;
            public string[] bones;
            public Bounds localBounds;
        }

        [Serializable]
        public class Outfit
        {
            public TravellerOutfitId id;
            public Part[] parts;
        }

        [Serializable]
        public class SceneRule
        {
            [Tooltip("Partie du nom de la scène (sans tenir compte de la casse).")]
            public string sceneNameContains;
            public TravellerOutfitId outfit;
        }

        public Outfit[] outfits = Array.Empty<Outfit>();

        [Tooltip("Chapitre de chaque scène : la première règle dont le texte figure dans le nom de la scène l'emporte.")]
        public SceneRule[] scenes =
        {
            new SceneRule { sceneNameContains = "Medina", outfit = TravellerOutfitId.Medina },
            new SceneRule { sceneNameContains = "SidiBou", outfit = TravellerOutfitId.SidiBou },
            new SceneRule { sceneNameContains = "Sahara", outfit = TravellerOutfitId.Sahara },
        };

        [Tooltip("Tenue d'une scène qu'aucune règle ne reconnaît.")]
        public TravellerOutfitId fallback = TravellerOutfitId.SidiBou;

        public TravellerOutfitId ForScene(string sceneName)
        {
            if (!string.IsNullOrEmpty(sceneName))
                foreach (var r in scenes)
                    if (!string.IsNullOrEmpty(r.sceneNameContains) && sceneName.IndexOf(r.sceneNameContains, StringComparison.OrdinalIgnoreCase) >= 0)
                        return r.outfit;
            return fallback;
        }

        public Outfit Get(TravellerOutfitId id)
        {
            foreach (var o in outfits) if (o != null && o.id == id) return o;
            return null;
        }
    }
}
