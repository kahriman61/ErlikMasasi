using System.Linq;
using System.Collections.Generic;
using ErlikMasasi.Story;
using static ErlikMasasi.Story.Condition;

namespace ErlikMasasi.Content
{
    public sealed class BossInfo
    {
        public BossInfo(int floor, string name, string theme, string hack, string note, params string[] diceIds)
        {
            Floor = floor;
            Name = name;
            Theme = theme;
            Hack = hack;
            Note = note;
            DiceIds = diceIds;
        }

        public int Floor { get; }
        public string Name { get; }
        public string Theme { get; }
        public string Hack { get; }
        public string Note { get; }

        /// <summary>Kat beyinin 6 zarlık seti (ZarKatalogu kimlikleri).</summary>
        public IReadOnlyList<string> DiceIds { get; }
    }

    /// <summary>Hikâye brifindeki (Sürüm 1) tüm içerik: 9 kat beyi + Erlik, 4 konuşma, 6 son.</summary>
    public static class SampleContent
    {
        public static class Flags
        {
            public const string RuhlaraYolActi = "ruhlara_yol_acti";
            public const string KereyBagislandi = "kerey_bagislandi";
            public const string KereySoyuldu = "kerey_soyuldu";
            public const string KereyMuttefik = "kerey_muttefik";
            public const string FinalCan = "final_can";
            public const string FinalRuh = "final_ruh";
            public const string CanTakasi = "can_takasi";
            public const string ErlikTahti = "erlik_tahti";
            public const string BirRuhuKurtardi = "bir_ruhu_kurtardi";
            public const string KizTanidi = "kiz_tanidi";
        }

        public static class Characters
        {
            public const string KayipRuh = "kayip_ruh";
            public const string ErlikKizlari = "erlik_kizlari";
            public const string Kerey = "kerey";
        }

        public static class Jokers
        {
            public const string ErlikZari = "erlik_zari";
        }

        public static readonly IReadOnlyList<BossInfo> Bosses = new[]
        {
            // Masadaki oyun: bas-kalk (Farkle tarzı). Hileler Zar/KatBeyiHileleri.cs'de.
            new BossInfo(1, "Karaş Han", "Karanlık", "Her atışta zarlarından biri karanlıkta kalır, değerini göremezsin.", "Öğretici boss.", "kemik", "kemik", "kemik", "kemik", "kemik", "kormos"),
            new BossInfo(2, "Matır Han", "Kaba kuvvet", "Masaya 300 puan önde başlar.", "Basit ama hissedilir dezavantaj.", "kemik", "kemik", "kemik", "kemik", "kemik", "fisilti"),
            new BossInfo(3, "Şıngay Han", "Yankı", "Turunun ilk atışında, senin son turda ayırdığın 1 ya da 5'i kendi zarına kopyalar.", "Seni değerli zarı ayırırken düşündürür.", "kemik", "kemik", "kemik", "fisilti", "fisilti", "cift_ruh"),
            new BossInfo(4, "Kömür Han", "Ateş", "Bastığın turda en çok kullandığın yüz, sonraki turunda yanar ve puan yazmaz.", "Hep aynı yüze yaslanmayı cezalandırır.", "kemik", "kemik", "fisilti", "fisilti", "kara", "uc_goz"),
            new BossInfo(5, "Badış Han", "Bataklık", "Turun ilk atışında zarlarından biri balçıkta: 5 zarla atarsın, ilk zarı ayırınca kurtulur.", "Erlik'in tükürdüğü bataklıklara gönderme.", "kemik", "kemik", "balcik", "balcik", "balcik", "fisilti"),
            new BossInfo(6, "Yabaş Han", "Hırsız", "Maç boyunca bir Joker slotunu mühürler.", "Joker bağımlı build'leri sınar.", "kemik", "fisilti", "fisilti", "kut", "balcik", "tek_tamga"),
            new BossInfo(7, "Temir Han", "Demir", "İlk iki batışında demir zırhı tur puanını korur.", "Riskli oynayan rakibe karşı sabır ister.", "kut", "demir", "demir", "uc_goz", "uc_goz", "ulgen"),
            new BossInfo(8, "Uçar Han", "Kanat", "Elinde tek zar kalınca da sıcak zar sayılır, 6 zarla devam eder.", "Uzun turlar atar.", "fisilti", "fisilti", "kut", "kut", "tek_tamga", "kemik"),
            new BossInfo(9, "Kerey Han", "Babasının gölgesi", "Her atışta en kötü zarını yeniden atar; her tur bir kez, batacağı atışı baştan atar.", "Yenilince hikâye seçimi.", "kut", "kut", "ulgen", "ulgen", "kara", "iye"),
            new BossInfo(10, "Erlik Han", "İlk hilebaz", "Her atışta bir fazla zar atar, işe yaramazını ağzında saklar; saklı 1 ya da 5'i sonraki turuna geri koyar.", "Final. Saçı saklamayı kapatır.", "kut", "kut", "ulgen", "ulgen", "iye", "iye"),
        };

        public static readonly Dialogue KayipRuh = new Dialogue(
            "kayip_ruh", "Kayıp Ruh",
            "Kıl köprünün dibinde bir ruh ağlıyor: kızını bulamıyor, kızı yukarıda bekliyor.",
            new[]
            {
                new DialogueChoice("yol_tarif", "Yolu tarif et",
                    new[] { Effect.Karma(10), Effect.Affinity(Characters.KayipRuh, 1), Effect.Kut(5) }),
                new DialogueChoice("kut_al", "Kut'unu ver, yol göstereyim",
                    new[] { Effect.Karma(-12), Effect.Kut(20) }),
                new DialogueChoice("gec", "Kendi derdim bana yeter",
                    new[] { Effect.Karma(-2) }),
                new DialogueChoice("davul", "[Davul] Ruhu yukarı gönder",
                    new[] { Effect.Karma(15), Effect.Life(-1), Effect.SetFlag(Flags.RuhlaraYolActi), Effect.MetaFlag(Flags.BirRuhuKurtardi) },
                    KarmaAtLeast(20)),
            });

        public static readonly Dialogue ErlikKizi = new Dialogue(
            "erlik_kizi", "Erlik'in Kızı",
            "Davulunun sesini beğeniyor; bir şey verirsen zarların sırrını vereceğini söylüyor. İstediği: bir canın.",
            new[]
            {
                new DialogueChoice("pazarliga_girme", "Pazarlığa girme",
                    new[] { Effect.Karma(5) }),
                new DialogueChoice("kabul", "Kabul (1 can)",
                    new[] { Effect.Karma(-15), Effect.Life(-1), Effect.Joker(Jokers.ErlikZari), Effect.Affinity(Characters.ErlikKizlari, 1) }),
                new DialogueChoice("beni_taniyorsun", "\"Beni tanıyorsun\"",
                    new[] { Effect.Karma(-5), Effect.Joker(Jokers.ErlikZari), Effect.Affinity(Characters.ErlikKizlari, 2), Effect.MetaFlag(Flags.KizTanidi) },
                    DeathsAtLeast(3), hiddenWhenLocked: true),
                new DialogueChoice("vazgec", "Vazgeç",
                    new[] { Effect.Karma(2) }),
            });

        public static readonly Dialogue KereyHan = new Dialogue(
            "kerey_han", "Kerey Han",
            "Yenilmiş Kerey Han işinin bitirilmesini istiyor: babası zayıfları affetmez.",
            new[]
            {
                new DialogueChoice("bagisla", "Seni bağışlıyorum",
                    new[] { Effect.Karma(15), Effect.SetFlag(Flags.KereyBagislandi), Effect.Affinity(Characters.Kerey, 2) }),
                new DialogueChoice("soy", "Kut'unu alıyorum",
                    new[] { Effect.Karma(-15), Effect.Kut(40), Effect.SetFlag(Flags.KereySoyuldu) }),
                new DialogueChoice("ittifak", "Babana karşı bana katıl",
                    new[] { Effect.Karma(-5), Effect.SetFlag(Flags.KereyMuttefik) },
                    KarmaAtMost(-20)),
            });

        public static readonly Dialogue ErlikFinal = new Dialogue(
            "erlik_final", "Erlik Han",
            "Yenildiğini kabul ediyor; canın senin. Kökçe zincirlerinin içinden sana bakıyor. Erlik başka ne istediğini soruyor.",
            new[]
            {
                new DialogueChoice("can", "Sadece canımı istiyorum",
                    new[] { Effect.SetFlag(Flags.FinalCan) }),
                new DialogueChoice("ruh", "Ustamı da ver",
                    new[] { Effect.SetFlag(Flags.FinalRuh) },
                    KarmaAtLeast(30)),
                new DialogueChoice("takas", "Benim canımı al, ustamı bırak",
                    new[] { Effect.SetFlag(Flags.CanTakasi) },
                    All(KarmaAtLeast(0), Flag(Flags.RuhlaraYolActi))),
                new DialogueChoice("taht", "Tahtını istiyorum",
                    new[] { Effect.SetFlag(Flags.ErlikTahti) },
                    KarmaAtMost(-60)),
            });

        public static readonly IReadOnlyList<Ending> Endings = new[]
        {
            new Ending("ulgenin_isigi", "Ülgen'in Işığı",
                "Hem kendini hem ustan Kökçe'yi yeryüzüne çıkarırsın. Bağışladığın Kerey Han köprüde size yol açar.",
                100, All(Flag(Flags.FinalRuh), Flag(Flags.KereyBagislandi), KarmaAtLeast(60)), secret: true),
            new Ending("yeni_erlik", "Yeni Erlik",
                "Erlik'in tahtına oturursun. Kızları sana diz çöker. Yeraltının yeni hanı artık sensin.",
                100, All(Flag(Flags.ErlikTahti), KarmaAtMost(-70), AffinityAtLeast(Characters.ErlikKizlari, 2)), secret: true),
            new Ending("deli_dumrul", "Deli Dumrul'un Yolu",
                "Kendi canını verip ustanınkini kurtarırsın. Ülgen bu fedakârlığı görür ve ikinizi de bağışlar.",
                90, Flag(Flags.CanTakasi)),
            new Ending("ak_kam", "Ak Kam",
                "Ustanla birlikte bozkıra dönersin. Davulu artık sen çalarsın; ama yeraltında bıraktıkların peşini bırakmaz.",
                50, Flag(Flags.FinalRuh)),
            new Ending("kara_kam", "Kara Kam",
                "Canını geri alırsın ama yukarı çıkamazsın. Artık Erlik'e hizmet eden bir kara kamsın; ustanın zincirlerini sen tutarsın.",
                40, KarmaAtMost(-30)),
            new Ending("bozkira_donus", "Bozkıra Dönüş",
                "Canını kurtarırsın, ama ustan aşağıda kalır. Onun davulu bir daha eskisi gibi çalmaz.",
                0),
        };

        /// <summary>Bilinmez düğümü olay havuzu: Kayıp Ruh + <see cref="Olaylar"/> (11 olay).</summary>
        public static readonly IReadOnlyList<StoryEvent> Events = new[]
        {
            new StoryEvent("kayip_ruh", KayipRuh, weight: 10),
        }.Concat(Olaylar.Events).ToList();

        public static Dialogue DialogueById(string id)
        {
            switch (id)
            {
                case "kayip_ruh": return KayipRuh;
                case "erlik_kizi": return ErlikKizi;
                case "kerey_han": return KereyHan;
                case "erlik_final": return ErlikFinal;
                default: return Olaylar.ById(id);
            }
        }
    }
}
