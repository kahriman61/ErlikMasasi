using System.Collections.Generic;
using System.Linq;
using ErlikMasasi.Story;
using static ErlikMasasi.Story.Condition;

namespace ErlikMasasi.Content
{
    /// <summary>
    /// Bilinmez düğümlerinin olay havuzu: tuzaklar, armağanlar, pazarlıklar ve kurtarmaya gelinen ruhun izleri.
    /// Her olay bir run'da bir kez çıkar. Seçenek metinleri bedeli ve ödülü açıkça söyler.
    /// </summary>
    public static class Olaylar
    {
        public static class Flags
        {
            public const string FalBakildi = "fal_bakildi";
            public const string RuhunIzi = "ruhun_izi";
            public const string RuhSatinAlindi = "ruh_satin_alindi";
            public const string ErlikeHizmet = "erlike_hizmet";
            public const string YerSuTanidi = "yer_su_tanidi";
            public const string BoruAnaDost = "boru_ana_dost";
        }

        public static readonly Dialogue KemikFalci = new Dialogue(
            "kemik_falci", "Kemik Falcı",
            "Kör bir kadın bir koyunun kürek kemiğini ateşe tutmuş. Çatlaklarda yolunu okuyabileceğini söylüyor; karşılığında Kut istiyor.",
            new[]
            {
                new DialogueChoice("bak", "Falıma bak (20 Kut, Fısıltı Zarı)",
                    new[] { Effect.Kut(-20), Effect.Die("fisilti"), Effect.SetFlag(Flags.FalBakildi), Effect.Karma(2) },
                    KutAtLeast(20)),
                new DialogueChoice("cal", "Kemiklerini çal (+25 Kut, Kara)",
                    new[] { Effect.Kut(25), Effect.Karma(-10) }),
                new DialogueChoice("gec", "Saygıyla selamla ve geç",
                    new[] { Effect.Karma(3) }),
            });

        public static readonly Dialogue KirikKopru = new Dialogue(
            "kirik_kopru", null,
            "Kıl köprünün bir parçası kopmuş. Alttaki karanlıktan soğuk eller uzanıyor, ayaklarını arıyor.",
            new[]
            {
                new DialogueChoice("davul", "Davulunu çal, elleri yatıştır (Ak)",
                    new[] { Effect.Karma(6) },
                    KarmaAtLeast(10)),
                new DialogueChoice("kut_at", "Ellere Kut at (15 Kut)",
                    new[] { Effect.Kut(-15), Effect.Karma(2) },
                    KutAtLeast(15)),
                new DialogueChoice("atla", "Atla ve tutun (1 can, +40 Kut)",
                    new[] { Effect.Life(-1), Effect.Kut(40) }),
                new DialogueChoice("dusur", "Elleri birbirine düşür (+25 Kut, Kara)",
                    new[] { Effect.Kut(25), Effect.Karma(-8) },
                    KarmaAtMost(-20)),
            });

        public static readonly Dialogue Akkus = new Dialogue(
            "akkus", "Akkuş",
            "Karanlıkta bembeyaz bir kuş beliriyor: Ülgen'in habercisi Akkuş. Kanatlarından yeryüzünün ışığı dökülüyor.",
            new[]
            {
                new DialogueChoice("dokun", "Kanadına dokun (can yenilenir)",
                    new[] { Effect.Heal(), Effect.Karma(5) }),
                new DialogueChoice("tuy", "Bir tüyünü dile (Ülgen Zarı)",
                    new[] { Effect.Die("ulgen"), Effect.Karma(2) }),
                new DialogueChoice("sat", "Kuşu yakala, Erlik'e sat (+60 Kut, çok Kara)",
                    new[] { Effect.Kut(60), Effect.Karma(-20) }),
            });

        public static readonly Dialogue GolgePazari = new Dialogue(
            "golge_pazari", "Kara Kamlar",
            "Erlik'e hizmet eden kara kamlar bir ruh pazarı kurmuş. Zincirli ruhlar sessizce bekliyor; içlerinden biri sana bakıyor.",
            new[]
            {
                new DialogueChoice("ozgur", "Bir ruhu satın al ve özgür bırak (40 Kut, Ak)",
                    new[] { Effect.Kut(-40), Effect.Karma(15), Effect.Affinity(SampleContent.Characters.KayipRuh, 1), Effect.SetFlag(Flags.RuhSatinAlindi) },
                    KutAtLeast(40)),
                new DialogueChoice("golge", "Kendi gölgeni sat (1 can, Ateş İyesi)",
                    new[] { Effect.Life(-1), Effect.Joker("ates_iyesi"), Effect.Karma(-10) }),
                new DialogueChoice("gec", "Gözünü kaçır ve geç",
                    new[] { Effect.Karma(-1) }),
            });

        public static readonly Dialogue SonmusOcak = new Dialogue(
            "sonmus_ocak", "Ocak İyesi",
            "Taşların arasında bir ocak sönmek üzere. İyesi kül rengine dönmüş, ateşi yaşatacak bir şey istiyor.",
            new[]
            {
                new DialogueChoice("besle", "Kut'unu ateşe at (25 Kut, Ocak İyesi yanına gelir)",
                    new[] { Effect.Kut(-25), Effect.Joker("ocak_iyesi"), Effect.Karma(8) },
                    KutAtLeast(25)),
                new DialogueChoice("koz", "Son közü cebine koy (+20 Kut, Kara)",
                    new[] { Effect.Kut(20), Effect.Karma(-8) }),
                new DialogueChoice("birak", "Bırak sönsün",
                    new[] { Effect.Karma(-2) }),
            });

        public static readonly Dialogue BoruAna = new Dialogue(
            "boru_ana", "Börü Ana",
            "Gök yeleli bir dişi kurt yolunu kesiyor. Arkasında yavrusu bir kara kam tuzağına kısılmış, inliyor.",
            new[]
            {
                new DialogueChoice("kurtar", "Yavruyu kurtar (1 can, Börü Tamgası)",
                    new[] { Effect.Life(-1), Effect.Joker("boru_tamgasi"), Effect.Karma(12), Effect.SetFlag(Flags.BoruAnaDost) }),
                new DialogueChoice("kovala", "Kurdu taşla kovala (+15 Kut, Kara)",
                    new[] { Effect.Kut(15), Effect.Karma(-6) }),
                new DialogueChoice("gec", "Uzaktan dolaş",
                    new[] { Effect.Karma(-1) }),
            });

        public static readonly Dialogue YerSu = new Dialogue(
            "yer_su", "Yer-Su",
            "Kayaların arasından su sızıyor. Yer-Su'nun ruhu taşların içinden konuşuyor: bir şarkı istiyor.",
            new[]
            {
                new DialogueChoice("sarki", "Davulunla şarkı söyle (Ak, Çukur Zar)",
                    new[] { Effect.Karma(6), Effect.Die("cukur") }),
                new DialogueChoice("ic", "Sudan iç (can yenilenir)",
                    new[] { Effect.Heal(), Effect.Karma(-3) }),
                new DialogueChoice("tani", "\"Beni hatırlıyor musun?\"",
                    new[] { Effect.Joker("yer_iyesi"), Effect.Karma(5), Effect.MetaFlag(Flags.YerSuTanidi) },
                    DeathsAtLeast(3), hiddenWhenLocked: true),
            });

        public static readonly Dialogue RuhunIzi = new Dialogue(
            "ruhun_izi", null,
            "Taşa kazınmış bir tamga: kurtarmaya geldiğin ruhun işareti. Biri onu buradan, daha da aşağıya geçirmiş.",
            new[]
            {
                new DialogueChoice("davul", "Tamgaya davulunla dokun (Ak)",
                    new[] { Effect.SetFlag(Flags.RuhunIzi), Effect.Affinity(SampleContent.Characters.KayipRuh, 2), Effect.Karma(10) },
                    KarmaAtLeast(30)),
                new DialogueChoice("izle", "İzi takip et",
                    new[] { Effect.SetFlag(Flags.RuhunIzi), Effect.Karma(5) }),
                new DialogueChoice("unut", "Unut onu, kendi canına bak (+30 Kut, Kara)",
                    new[] { Effect.Kut(30), Effect.Karma(-10) }),
            });

        public static readonly Dialogue ErlikElcisi = new Dialogue(
            "erlik_elcisi", "Erlik'in Kara Kuşu",
            "Kara bir kuş omzuna konuyor, sesi Erlik'in sesi: \"Han senden küçük bir iyilik ister. Bir ruhu ona geri götür.\"",
            new[]
            {
                new DialogueChoice("kabul", "Kabul et (+60 Kut, çok Kara)",
                    new[] { Effect.Kut(60), Effect.Karma(-15), Effect.Affinity(SampleContent.Characters.ErlikKizlari, 1), Effect.SetFlag(Flags.ErlikeHizmet) }),
                new DialogueChoice("reddet", "Reddet (Ak)",
                    new[] { Effect.Karma(8) }),
                new DialogueChoice("kandir", "Kuşu kandır, Kut'u al, ruhu bırak (+80 Kut)",
                    new[] { Effect.Kut(80), Effect.Karma(-5) },
                    KarmaAtMost(-40)),
            });

        public static readonly Dialogue ZarHirsizi = new Dialogue(
            "zar_hirsizi", "Kormos",
            "Bir Kormos karanlıktan fırlayıp zarlarından birini kapıyor ve kaçıyor! Arkasında kırık bir Kormos zarı bırakmış.",
            new[]
            {
                new DialogueChoice("kos", "Peşinden koş (1 can, +30 Kut)",
                    new[] { Effect.Life(-1), Effect.Kut(30) }),
                new DialogueChoice("satin", "Zarını geri satın al (30 Kut)",
                    new[] { Effect.Kut(-30) },
                    KutAtLeast(30)),
                new DialogueChoice("birak", "Bırak gitsin (zarının yerine Kormos zarı kalır)",
                    new[] { Effect.Die("kormos") }),
            });

        public static readonly IReadOnlyList<StoryEvent> Events = new[]
        {
            new StoryEvent("kemik_falci", KemikFalci, weight: 10),
            new StoryEvent("kirik_kopru", KirikKopru, weight: 10),
            new StoryEvent("akkus", Akkus, weight: 8, condition: KarmaAtLeast(10), minFloor: 2),
            new StoryEvent("golge_pazari", GolgePazari, weight: 9, minFloor: 2),
            new StoryEvent("sonmus_ocak", SonmusOcak, weight: 9),
            new StoryEvent("boru_ana", BoruAna, weight: 8, minFloor: 2),
            new StoryEvent("yer_su", YerSu, weight: 9),
            new StoryEvent("ruhun_izi", RuhunIzi, weight: 12, minFloor: 4),
            new StoryEvent("erlik_elcisi", ErlikElcisi, weight: 8, minFloor: 3),
            new StoryEvent("zar_hirsizi", ZarHirsizi, weight: 7, minFloor: 2),
        };

        public static Dialogue ById(string id) => Events.FirstOrDefault(e => e.Id == id)?.Dialogue;
    }
}
