using System.Collections.Generic;

namespace ErlikMasasi.Tavla
{
    /// <summary>
    /// Basit sezgisel tavla botu: her atış seçeneği ve hamle dizisi için sonuç tahtayı puanlar, en iyisini seçer.
    /// Kormoslar, kara kamlar ve kat beyleri aynı botu farklı <see cref="BotProfile"/> ile kullanır.
    /// </summary>
    public sealed class TavlaBot
    {
        private readonly BotProfile profile;

        public TavlaBot(BotProfile profile = null)
        {
            this.profile = profile ?? BotProfile.Standard;
        }

        public (RollOption option, MoveSequence sequence) Choose(MatchState match, IReadOnlyList<RollOption> options)
        {
            RollOption bestOption = null;
            MoveSequence bestSequence = null;
            double bestScore = double.NegativeInfinity;

            foreach (RollOption option in options)
            {
                foreach (MoveSequence sequence in match.LegalSequences(option.Roll))
                {
                    double score = Evaluate(sequence.Result, match.Current) + option.HeldDie * profile.HeldDieValue;
                    if (score > bestScore)
                    {
                        bestScore = score;
                        bestOption = option;
                        bestSequence = sequence;
                    }
                }
            }
            return (bestOption, bestSequence);
        }

        public double Evaluate(BoardState board, Side side)
        {
            Side opponent = side.Opponent();
            if (board.HasWon(side)) return 10000;

            double score = (board.PipCount(opponent) - board.PipCount(side)) * profile.RaceWeight;
            score += (board.OnBar(opponent) - board.OnBar(side)) * profile.HitWeight;
            score += (board.BorneOff(side) - board.BorneOff(opponent)) * profile.BearOffWeight;

            for (int p = 1; p <= BoardState.PointCount; p++)
            {
                int count = board.Count(side, p);
                if (count == 1 && IsExposed(board, side, p))
                {
                    score -= profile.BlotPenalty * (p <= BoardState.HomeSize ? 1.2 : 1.0);
                }
                else if (count >= 2)
                {
                    score += p <= BoardState.HomeSize ? profile.HomePointValue : p <= 11 ? profile.HomePointValue * 0.5 : profile.HomePointValue * 0.25;
                }
            }
            return score;
        }

        /// <summary>Açık pul rakibin 1-12 pip menzilinde mi (doğrudan vuruş ihtimali)?</summary>
        private static bool IsExposed(BoardState board, Side side, int point)
        {
            Side opponent = side.Opponent();
            int pointForOpponent = BoardState.Bar - point;
            for (int q = BoardState.Bar; q > pointForOpponent; q--)
            {
                if (board.Count(opponent, q) == 0) continue;
                int distance = q - pointForOpponent;
                if (distance >= 1 && distance <= 12) return true;
            }
            return false;
        }
    }

    public sealed class BotProfile
    {
        public double RaceWeight = 1.0;
        public double HitWeight = 12.0;
        public double BearOffWeight = 6.0;
        public double BlotPenalty = 5.0;
        public double HomePointValue = 4.0;
        public double HeldDieValue = 0.8;

        public static BotProfile Standard => new BotProfile();

        /// <summary>Kat 1 kormosları: saldırganlığı düşük, açık pul bırakmaktan çekinmeyen bot.</summary>
        public static BotProfile Weak => new BotProfile { HitWeight = 4, BlotPenalty = 1, HomePointValue = 1.5 };

        public static BotProfile Aggressive => new BotProfile { HitWeight = 18, BlotPenalty = 3.5 };
    }
}
