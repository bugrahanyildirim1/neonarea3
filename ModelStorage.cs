using System;
using System.IO;
using UnityEngine;

namespace NeonArena.AI
{
    /// <summary>
    /// Model dosyaları. Eğitimsiz başlangıç YALNIZCA ScratchPath'e yazar,
    /// böylece eğitimli modelin (TrainedPath) üzerine asla yazılmaz.
    /// </summary>
    public static class ModelStorage
    {
        public static string TrainedPath { get { return Path.Combine(Application.persistentDataPath, "enemy_trained.json"); } }
        public static string ScratchPath { get { return Path.Combine(Application.persistentDataPath, "enemy_untrained_session.json"); } }

        public static void Save(string path, NetworkData d)
        {
            try { File.WriteAllText(path, JsonUtility.ToJson(d)); }
            catch (Exception e) { Debug.LogWarning("Model kaydedilemedi: " + e.Message); }
        }

        public static NetworkData Load(string path)
        {
            try
            {
                if (!File.Exists(path)) return null;
                return JsonUtility.FromJson<NetworkData>(File.ReadAllText(path));
            }
            catch (Exception e) { Debug.LogWarning("Model okunamadı: " + e.Message); return null; }
        }

        /// <summary>Önce oyuncunun kayıtlı eğitimli modeli, yoksa oyunla gelen Resources/enemy_pretrained.json.</summary>
        public static NetworkData LoadPretrained()
        {
            var d = Load(TrainedPath);
            if (d != null) return d;
            var ta = Resources.Load<TextAsset>("enemy_pretrained");
            return ta != null ? JsonUtility.FromJson<NetworkData>(ta.text) : null;
        }
    }
}
