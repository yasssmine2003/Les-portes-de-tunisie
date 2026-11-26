using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace PortesDeTunisie
{
    /// <summary>Progression d'un défi dans la sauvegarde.</summary>
    [Serializable]
    public class ChallengeRecord
    {
        public string id;
        public ChallengeState state;
        public int stars;           // meilleur résultat (0 si jamais réussi)
        public float bestTime;      // secondes, 0 si jamais réussi
        public int attempts;
        public int hintsUsed;       // indices de la tentative en cours (remis à zéro à chaque tentative)
        public int failures;        // erreurs de la tentative en cours
    }

    /// <summary>Brouillard d'exploration d'une scène (Phase 2) : masque encodé en base64.</summary>
    [Serializable]
    public class FogRecord { public string scene; public int size; public string mask; }

    /// <summary>Réglages joueur (accessibilité). Les surcharges de touches sont au format JSON de l'Input System.</summary>
    [Serializable]
    public class SettingsRecord
    {
        public float masterVolume = 1f, musicVolume = 0.8f, sfxVolume = 1f, ambienceVolume = 0.9f;
        public bool subtitles = true;
        public bool goldenPath = true;
        public string bindingOverrides = "";
    }

    /// <summary>Contenu unique du fichier de sauvegarde (un seul JSON pour tout le jeu).</summary>
    [Serializable]
    public class SaveData
    {
        public int version = 1;
        public List<ChallengeRecord> challenges = new();
        public List<string> fragments = new();      // ids des DoorPatternData obtenus
        public List<string> heritageCards = new();  // ids des HeritageCardData obtenues
        public List<string> discoveries = new();    // ids des DiscoveryData lues
        public List<string> flags = new();          // drapeaux narratifs
        public List<string> secrets = new();        // khamsas cachées et autres secrets
        public List<string> cinematicsSeen = new(); // cinématiques passables après un premier visionnage
        public List<string> items = new();          // objets précieux (KeyItemData), ex. la clé de Sidi Bou Saïd
        public List<FogRecord> fog = new();
        public SettingsRecord settings = new();
    }

    /// <summary>
    /// Sauvegarde persistante en JSON (Application.persistentDataPath/portes_de_tunisie.json).
    /// Écriture atomique (fichier temporaire puis remplacement) pour ne jamais corrompre la partie.
    /// Les tests automatisés de l'éditeur jouent sur une sauvegarde vierge en mémoire, sans toucher au fichier.
    /// </summary>
    public static class SaveSystem
    {
        public const string FileName = "portes_de_tunisie.json";
        /// <summary>Clé de SessionState posée par les outils de test : la prochaine partie démarre vierge et n'écrit rien.</summary>
        public const string EphemeralFlag = "PDT.EphemeralSave";

        static SaveData _data;
        static bool _ephemeral;

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);
        public static bool IsEphemeral => _ephemeral;

        /// <summary>Données courantes (chargées à la première lecture).</summary>
        public static SaveData Data { get { if (_data == null) Load(); return _data; } }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            _data = null; _ephemeral = false;
#if UNITY_EDITOR
            if (UnityEditor.SessionState.GetBool(EphemeralFlag, false))
            {
                UnityEditor.SessionState.SetBool(EphemeralFlag, false);
                _ephemeral = true;
            }
#endif
        }

        public static void Load()
        {
            _data = null;
            if (!_ephemeral && File.Exists(FilePath))
            {
                try { _data = JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath)); }
                catch (Exception e) { Debug.LogWarning($"[Save] Sauvegarde illisible, nouvelle partie : {e.Message}"); }
            }
            _data ??= new SaveData();
            _data.settings ??= new SettingsRecord();
            _data.items ??= new List<string>();
        }

        public static void Save()
        {
            if (_data == null || _ephemeral) return;
            try
            {
                string tmp = FilePath + ".tmp";
                File.WriteAllText(tmp, JsonUtility.ToJson(_data, true));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(tmp, FilePath);
            }
            catch (Exception e) { Debug.LogError($"[Save] Échec de l'écriture : {e.Message}"); }
        }

        /// <summary>Efface la progression (menu de l'éditeur, futur bouton « Nouvelle partie »).</summary>
        public static void DeleteSave()
        {
            _data = new SaveData();
            if (File.Exists(FilePath)) File.Delete(FilePath);
        }

        // ---------------------------------------------------------------- accès pratiques
        public static ChallengeRecord Challenge(string id)
        {
            var r = Data.challenges.Find(c => c.id == id);
            if (r == null) { r = new ChallengeRecord { id = id, state = ChallengeState.Locked }; Data.challenges.Add(r); }
            return r;
        }

        public static bool HasItem(string id) => !string.IsNullOrEmpty(id) && Data.items != null && Data.items.Contains(id);

        /// <summary>Ajoute un objet précieux (sans doublon) et sauvegarde. Renvoie true s'il est nouveau.</summary>
        public static bool AddItem(string id)
        {
            Data.items ??= new List<string>();
            if (!AddUnique(Data.items, id)) return false;
            Save();
            return true;
        }

        public static bool HasFlag(string f) => !string.IsNullOrEmpty(f) && Data.flags.Contains(f);

        /// <summary>Ajoute un id à une liste sans doublon. Renvoie true s'il est nouveau.</summary>
        public static bool AddUnique(List<string> list, string id)
        {
            if (string.IsNullOrEmpty(id) || list.Contains(id)) return false;
            list.Add(id);
            return true;
        }
    }
}
