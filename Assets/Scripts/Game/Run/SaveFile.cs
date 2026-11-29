using System;
using System.IO;
using ErlikMasasi.Story;
using UnityEngine;

namespace ErlikMasasi.Game.Run
{
    /// <summary>Kalıcı durumu (ölümler, sonlar, kalıcı bayraklar) persistentDataPath altında tutar.</summary>
    public static class SaveFile
    {
        private const string FileName = "erlik_meta.txt";

        public static string Path => System.IO.Path.Combine(Application.persistentDataPath, FileName);

        public static void Load(MetaState meta)
        {
            try
            {
                string text = File.Exists(Path) ? File.ReadAllText(Path) : null;
                MetaSave.TryLoad(text, meta);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Kayıt okunamadı, sıfırdan başlanıyor: {e.Message}");
                MetaSave.TryLoad(null, meta);
            }
        }

        public static void Save(MetaState meta)
        {
            try
            {
                // Önce geçici dosyaya yaz, sonra yerine koy: yazarken kapanırsa eski kayıt bozulmaz.
                string temp = Path + ".tmp";
                File.WriteAllText(temp, MetaSave.Serialize(meta));
                if (File.Exists(Path)) File.Replace(temp, Path, null);
                else File.Move(temp, Path);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Kayıt yazılamadı: {e.Message}");
            }
        }
    }
}
