using System;
using System.Linq;

namespace ErlikMasasi.Zar
{
    /// <summary>
    /// Sezgisel bas-kalk botu. Kormoslar, kara kamlar ve kat beyleri aynı botu farklı <see cref="ZarBotProfile"/> ile kullanır.
    /// </summary>
    public sealed class ZarBot
    {
        // Kalan zar sayısına göre o zarlarla devam etmenin kaba değeri (indeks = kalan zar).
        private static readonly int[] RemainingDiceValue = { 0, 0, 25, 70, 130, 210, 320 };

        private readonly ZarBotProfile profile;

        public ZarBot(ZarBotProfile profile = null) => this.profile = profile ?? ZarBotProfile.Standard;

        /// <summary>Sıradaki adımı oynar: at, ayır ya da bas. Maç bitene ya da sıra karşıya geçene kadar çağrılabilir.</summary>
        public void Step(DiceMatch match)
        {
            switch (match.Phase)
            {
                case MatchPhase.NeedRoll:
                    match.Roll();
                    break;
                case MatchPhase.NeedKeep:
                    match.Keep(ChooseKeep(match));
                    break;
                case MatchPhase.RollOrBank:
                    if (ShouldBank(match)) match.Bank();
                    else match.Roll();
                    break;
            }
        }

        /// <summary>Bir turu baştan sona oynar.</summary>
        public void PlayTurn(DiceMatch match)
        {
            Side side = match.Current;
            int guard = 0;
            while (match.Phase != MatchPhase.Over && match.Current == side && guard++ < 200) Step(match);
        }

        public int[] ChooseKeep(DiceMatch match)
        {
            var burned = match.BurnedFaces();
            int[] best = null;
            double bestValue = double.NegativeInfinity;

            foreach (int[] selection in FarkleScoring.ValidSelections(match.CurrentRoll, burned))
            {
                int points = FarkleScoring.Score(FarkleScoring.Values(match.CurrentRoll, selection), burned);
                int left = match.DiceLeft - selection.Length;
                if (left <= 0) left = DiceMatch.DiceCount;
                double value = points + RemainingDiceValue[left] * profile.ContinueWeight;
                if (value > bestValue)
                {
                    bestValue = value;
                    best = selection;
                }
            }

            return best ?? throw new InvalidOperationException("Ayrılacak puanlı zar yok");
        }

        public bool ShouldBank(DiceMatch match)
        {
            Side me = match.Current;
            int mine = match.Score(me) + match.TurnPoints;
            if (mine >= match.Target) return true;

            int dice = match.DiceLeft;
            if (dice >= DiceMatch.DiceCount) return false;

            int threshold = dice switch
            {
                1 => 250,
                2 => 300,
                3 => 400,
                4 => 1000,
                _ => 2000,
            };

            // Rakip hedefe yakınsa daha fazla risk al.
            int theirs = match.Score(me.Opponent());
            if (match.Target - theirs <= 1000) threshold = (int)(threshold * 1.6);

            return match.TurnPoints >= threshold * profile.Greed;
        }
    }

    public sealed class ZarBotProfile
    {
        /// <summary>1'den büyükse daha çok risk alır (daha geç basar).</summary>
        public double Greed = 1.0;

        /// <summary>Zar elde tutmaya verilen önem.</summary>
        public double ContinueWeight = 1.0;

        public static ZarBotProfile Standard => new ZarBotProfile();
        public static ZarBotProfile Timid => new ZarBotProfile { Greed = 0.6, ContinueWeight = 0.5 };
        public static ZarBotProfile Greedy => new ZarBotProfile { Greed = 1.5, ContinueWeight = 1.3 };
    }
}
