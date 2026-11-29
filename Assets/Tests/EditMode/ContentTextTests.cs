using System.Collections.Generic;
using System.IO;
using System.Linq;
using ErlikMasasi.Content;
using ErlikMasasi.Story;
using ErlikMasasi.Zar;
using NUnit.Framework;

namespace ErlikMasasi.Tests
{
    public class ContentTextTests
    {
        private static IEnumerable<(string where, string text)> AllTexts()
        {
            for (int floor = 1; floor <= 10; floor++)
            {
                BossLines lines = KatBeyiSozleri.ForFloor(floor);
                yield return ($"söz {floor} giriş", lines.Intro);
                yield return ($"söz {floor} yenilgi", lines.Defeated);
                yield return ($"söz {floor} alay", lines.Taunt);
            }

            foreach (BossInfo boss in SampleContent.Bosses)
            {
                yield return ($"{boss.Name} ad", boss.Name);
                yield return ($"{boss.Name} tema", boss.Theme);
                yield return ($"{boss.Name} hile", boss.Hack);
            }

            var dialogues = SampleContent.Events.Select(e => e.Dialogue)
                .Concat(new[] { SampleContent.ErlikKizi, SampleContent.KereyHan, SampleContent.ErlikFinal });
            foreach (Dialogue d in dialogues)
            {
                yield return ($"{d.Id} konuşan", d.Speaker);
                yield return ($"{d.Id} metin", d.Text);
                foreach (DialogueChoice c in d.Choices)
                {
                    yield return ($"{d.Id}/{c.Id}", c.Text);
                    if (c.Condition != null) yield return ($"{d.Id}/{c.Id} ipucu", c.Condition.Hint);
                }
            }

            foreach (Ending e in SampleContent.Endings)
            {
                yield return ($"son {e.Id} başlık", e.Title);
                yield return ($"son {e.Id} metin", e.Text);
            }

            foreach (JokerDef j in Jokerler.All)
            {
                yield return ($"joker {j.Id}", j.Name);
                yield return ($"joker {j.Id} I", j.Describe(1));
                yield return ($"joker {j.Id} II", j.Describe(2));
            }

            foreach (DieDef d in ZarKatalogu.All)
            {
                yield return ($"zar {d.Id}", d.Name);
                yield return ($"zar {d.Id} açıklama", d.Desc);
            }
        }

        [Test]
        public void EveryText_UsesOnlyPixelFontGlyphs()
        {
            string glyphs = File.ReadAllLines("Assets/Resources/Art/font.txt")[0];
            var allowed = new HashSet<char>(glyphs) { ' ', '\n' };

            var problems = new List<string>();
            foreach ((string where, string text) in AllTexts())
            {
                if (text == null) continue;
                string missing = new string(text.Where(c => !allowed.Contains(c)).Distinct().ToArray());
                if (missing.Length > 0) problems.Add($"{where}: '{missing}'");
            }
            Assert.IsEmpty(problems, "Fontta olmayan karakterler:\n" + string.Join("\n", problems));
        }

        [Test]
        public void EveryBoss_HasAllThreeLines()
        {
            for (int floor = 1; floor <= 10; floor++)
            {
                BossLines lines = KatBeyiSozleri.ForFloor(floor);
                Assert.IsNotEmpty(lines.Intro);
                Assert.IsNotEmpty(lines.Defeated);
                Assert.IsNotEmpty(lines.Taunt);
            }
        }
    }
}
