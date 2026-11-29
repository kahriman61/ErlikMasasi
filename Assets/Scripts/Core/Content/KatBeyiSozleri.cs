using System;
using System.Collections.Generic;

namespace ErlikMasasi.Content
{
    /// <summary>Bir kat beyinin masadaki sözleri: oturmadan önce, yenilince, Kam'ı yenince.</summary>
    public sealed class BossLines
    {
        public BossLines(string intro, string defeated, string taunt)
        {
            Intro = intro;
            Defeated = defeated;
            Taunt = taunt;
        }

        public string Intro { get; }
        public string Defeated { get; }
        public string Taunt { get; }
    }

    /// <summary>
    /// Dokuz oğul ve Erlik'in sözleri. Her biri Kam'ın ustası Ulu Kam Kökçe'den bir iz verir:
    /// iniş boyunca ustanın Erlik'in sarayına zincirle götürüldüğü parça parça öğrenilir.
    /// </summary>
    public static class KatBeyiSozleri
    {
        /// <summary>Kam'ın kurtarmaya indiği ustası.</summary>
        public const string Usta = "Ulu Kam Kökçe";
        public const string UstaKisa = "Kökçe";

        private static readonly IReadOnlyList<BossLines> Lines = new[]
        {
            new BossLines(
                "Karanlıkta tek bir göz parlıyor. \"Davulunu tanıdım, kam. O davul eskiden Kökçe'nin elindeydi. Ustan da buradan geçti; karanlıkta yolunu bulamadı.\"",
                "\"Işığın gözümü yaktı. Ustan aşağıya, babamın sarayına götürüldü. Acele et.\"",
                "\"Karanlıkta herkes kaybolur. Ustan da kayboldu.\""),
            new BossLines(
                "\"Ustan yaşlı bir adamdı, zarı tutarken eli titriyordu. Ondan çok önde başlamıştım. Sana da biraz yeter.\"",
                "\"Güç her şey değilmiş. Ustan da böyle derdi, ben gülerdim.\"",
                "\"Kuvvet kazanır, kam. Hep kazanır.\""),
            new BossLines(
                "Sesin kayalarda yankılanıyor ama yankı senin sesin değil. \"Ustanın son duasını hâlâ saklıyorum. Dinlemek istersen önce yen beni.\"",
                "Yankı söner. Geriye yaşlı bir sesin fısıltısı kalır: \"Davulu bırakma.\"",
                "\"Ne ayırırsan ben de onu alırım.\""),
            new BossLines(
                "\"Ustanın kartal tüylerini ocağımda yaktım. Hep aynı yüze güvenirdi, tıpkı senin gibi.\"",
                "\"Ateşim söndü. Ustan buradan geçerken ocağı bir kez daha yakmıştı. Sen de onun gibisin.\"",
                "\"Yandın, kam. Hep aynı yere bastın.\""),
            new BossLines(
                "Ayakların balçığa gömülüyor. \"Ustan burada üç gün çamura saplı kaldı. Ben izledim. Sen kaç gün dayanırsın?\"",
                "\"Çamurdan çıktın. Ustan da çıkmıştı, ama artık senin yüzünü hatırlamıyordu.\"",
                "\"Balçık sabırlıdır. Seni de bekler.\""),
            new BossLines(
                "\"Ustanın tamgasını ben çaldım. Seninkilerden birini de alacağım.\"",
                "Yabaş avucunu açıyor: içinde kararmış eski bir tamga, ustanın tamgası. \"Al. Bana zaten uğur getirmedi.\"",
                "\"Çalınan geri gelmez, kam.\""),
            new BossLines(
                "\"Ustan zırhımı delemedi. Sen de delemeyeceksin.\"",
                "Demir zırh paslanıp dökülüyor. \"Ustanın sözü kulağımda: 'Demir de çürür' demişti.\"",
                "\"Demir bekler. Demir kazanır.\""),
            new BossLines(
                "\"Ustanı kanatlarımla sarayın kapısına ben taşıdım. Babam onu orada bekliyordu.\"",
                "\"Kanadım kırıldı. Sarayın kapısı açık, kam. Ustan kapının ardında, zincirde.\"",
                "\"Yerde sürünen, kanatlıyı yenemez.\""),
            new BossLines(
                "\"Ustan bana zar atmayı öğretti, biliyor musun? Babam onu zincire vurdu, o da bana zar öğretti. Şimdi öğrendiklerimi sana karşı kullanacağım.\"",
                "\"Ustanın öğrettiği gibi oynadın.\"",
                "\"Ustanın öğrencisi olmak yetmiyor.\""),
            new BossLines(
                "Gümüş tahtın dibinde zincirli, yaşlı bir kam: Ulu Kam Kökçe. Seni görünce gözleri doluyor.\n\nErlik zarlarını avucunda sallıyor: \"Son masa. Kazanırsan canın senin. Ötesini sonra konuşuruz.\"",
                "Erlik Han zarlarını masaya bırakıyor. Kökçe'nin zincirleri titriyor.",
                "\"Ustan da tam burada kaybetmişti.\""),
        };

        /// <summary>Kat 1-9 kat beyleri, kat 10 Erlik.</summary>
        public static BossLines ForFloor(int floor)
        {
            if (floor < 1 || floor > Lines.Count) throw new ArgumentOutOfRangeException(nameof(floor));
            return Lines[floor - 1];
        }
    }
}
