using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace ErlikMasasi.Story
{
    /// <summary>
    /// Run'lar arası kalıcı durumun (ölüm sayısı, görülen sonlar, kalıcı bayraklar) düz metin kaydı.
    /// Satır biçimi: "anahtar=değer". Bilinmeyen satırlar yok sayılır, böylece eski kayıtlar bozulmaz.
    /// </summary>
    public static class MetaSave
    {
        public const int Version = 1;

        public static string Serialize(MetaState meta)
        {
            var sb = new StringBuilder();
            sb.Append("version=").Append(Version).Append('\n');
            sb.Append("deaths=").Append(meta.Deaths.ToString(CultureInfo.InvariantCulture)).Append('\n');
            foreach (string ending in meta.SeenEndings.OrderBy(e => e, StringComparer.Ordinal)) sb.Append("ending=").Append(ending).Append('\n');
            foreach (string flag in meta.PermanentFlags.OrderBy(f => f, StringComparer.Ordinal)) sb.Append("flag=").Append(flag).Append('\n');
            return sb.ToString();
        }

        /// <summary>Kaydı okur. Boş ya da bozuk metin, durumu sıfır olarak bırakır; false döner.</summary>
        public static bool TryLoad(string text, MetaState meta)
        {
            if (string.IsNullOrWhiteSpace(text))
            {
                meta.Restore(0, Array.Empty<string>(), Array.Empty<string>());
                return false;
            }

            int deaths = 0;
            var endings = new List<string>();
            var flags = new List<string>();
            bool sawDeaths = false;

            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string key = line.Substring(0, eq);
                string value = line.Substring(eq + 1);
                switch (key)
                {
                    case "deaths":
                        sawDeaths = int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out deaths) && deaths >= 0;
                        if (!sawDeaths) deaths = 0;
                        break;
                    case "ending":
                        if (value.Length > 0) endings.Add(value);
                        break;
                    case "flag":
                        if (value.Length > 0) flags.Add(value);
                        break;
                }
            }

            meta.Restore(deaths, endings, flags);
            return sawDeaths;
        }
    }
}
