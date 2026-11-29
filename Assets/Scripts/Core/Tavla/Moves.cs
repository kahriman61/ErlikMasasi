using System;
using System.Collections.Generic;
using System.Linq;

namespace ErlikMasasi.Tavla
{
    /// <summary>İki zarlık atış. Çift gelirse dört hamle yapılır.</summary>
    public readonly struct DiceRoll : IEquatable<DiceRoll>
    {
        public DiceRoll(int a, int b)
        {
            if (a < 1 || a > 6 || b < 1 || b > 6) throw new ArgumentOutOfRangeException(nameof(a), "Zar 1-6 arası olmalı");
            A = Math.Max(a, b);
            B = Math.Min(a, b);
        }

        public int A { get; }
        public int B { get; }
        public bool IsDouble => A == B;
        public int High => A;
        public int Low => B;

        public int[] Dice => IsDouble ? new[] { A, A, A, A } : new[] { A, B };

        public bool Equals(DiceRoll other) => A == other.A && B == other.B;
        public override bool Equals(object obj) => obj is DiceRoll other && Equals(other);
        public override int GetHashCode() => A * 7 + B;
        public override string ToString() => $"{A}-{B}";
    }

    /// <summary>Tek bir pulun tek zarla hareketi. Haneler hamleyi yapan tarafın bakış açısında.</summary>
    public readonly struct Move
    {
        public Move(int from, int to, int die, bool hit, bool bounced)
        {
            From = from;
            To = to;
            Die = die;
            Hit = hit;
            Bounced = bounced;
        }

        public int From { get; }
        public int To { get; }
        public int Die { get; }
        public bool Hit { get; }

        /// <summary>Vuruş Temir Han'ın zırhına çarptı: pul yerinde kaldı, zar harcandı.</summary>
        public bool Bounced { get; }

        public bool IsBearOff => To == BoardState.Off;
        public bool IsEntry => From == BoardState.Bar;

        public override string ToString()
        {
            string from = From == BoardState.Bar ? "bar" : From.ToString();
            string to = To == BoardState.Off ? "off" : To.ToString();
            return $"{from}/{to}{(Hit ? "*" : "")}{(Bounced ? "(zırh)" : "")}";
        }
    }

    /// <summary>Bir turda yapılan hamlelerin tamamı ve sonuçtaki tahta.</summary>
    public sealed class MoveSequence
    {
        public MoveSequence(IReadOnlyList<Move> moves, BoardState result)
        {
            Moves = moves;
            Result = result;
        }

        public IReadOnlyList<Move> Moves { get; }
        public BoardState Result { get; }
        public int HitCount => Moves.Count(m => m.Hit && !m.Bounced);

        public override string ToString() => Moves.Count == 0 ? "(hamle yok)" : string.Join(" ", Moves);
    }

    /// <summary>Tek hamle kuralları: hane kapalı mı, nereye iner, vurur mu, toplama yapılabilir mi.</summary>
    public static class MoveRules
    {
        public static bool IsClosedFor(BoardState board, Side mover, int point)
        {
            if (board.OpponentCountAt(mover, point) >= 2) return true;
            if (mover == Side.Kam && board.BurnTurns[point] > 0) return true;
            return false;
        }

        public static bool TryCreate(BoardState board, Side mover, int from, int die, out Move move)
        {
            move = default;
            if (board.Count(mover, from) <= 0) return false;
            if (board.OnBar(mover) > 0 && from != BoardState.Bar) return false;

            int distance = die;
            if (mover == Side.Kam && from <= BoardState.PointCount && board.Swamp[from])
            {
                distance = Math.Max(1, die - 1);
            }

            int target = from - distance;
            if (target >= 1)
            {
                if (IsClosedFor(board, mover, target))
                {
                    if (mover != Side.Rakip || !board.RakipLeapsGates) return false;
                    target = FindLeapTarget(board, mover, target);
                    if (target < 1) return false;
                }

                bool hit = board.OpponentCountAt(mover, target) == 1;
                bool bounced = hit && mover == Side.Kam && board.RakipShield > 0;
                move = new Move(from, target, die, hit, bounced);
                return true;
            }

            // Toplama
            if (!board.AllHome(mover)) return false;
            if (target < 0 && board.HighestOccupied(mover) != from) return false;
            move = new Move(from, BoardState.Off, die, false, false);
            return true;
        }

        private static int FindLeapTarget(BoardState board, Side mover, int closedPoint)
        {
            for (int p = closedPoint - 1; p >= 1; p--)
            {
                if (!IsClosedFor(board, mover, p)) return p;
            }
            return -1;
        }

        /// <summary>Hamleyi tahtaya uygular (tahtayı değiştirir).</summary>
        public static void Apply(BoardState board, Side mover, Move move)
        {
            if (move.Bounced)
            {
                board.RakipShield--;
                return;
            }

            if (move.Hit)
            {
                board.SendToBar(mover.Opponent(), BoardState.Bar - move.To);
            }
            board.Shift(mover, move.From, move.To);
        }
    }

    /// <summary>
    /// Bir atış için tüm yasal tur dizilerini üretir. Tavla kuralları:
    /// mümkün olan en çok zar kullanılmalı; tek zar kullanılabiliyorsa büyük zar tercih edilmeli.
    /// </summary>
    public static class MoveGenerator
    {
        public static List<MoveSequence> Generate(BoardState board, Side mover, DiceRoll roll)
        {
            var found = new List<MoveSequence>();
            var visited = new HashSet<string>();
            Search(board, mover, new List<int>(roll.Dice), new List<Move>(), found, visited);

            if (found.Count == 0)
            {
                return new List<MoveSequence> { new MoveSequence(Array.Empty<Move>(), board.Clone()) };
            }

            int maxLength = found.Max(s => s.Moves.Count);
            IEnumerable<MoveSequence> legal = found.Where(s => s.Moves.Count == maxLength);

            if (!roll.IsDouble && maxLength == 1)
            {
                var withHigh = legal.Where(s => s.Moves[0].Die == roll.High).ToList();
                if (withHigh.Count > 0) legal = withHigh;
            }

            var unique = new List<MoveSequence>();
            var seenResults = new HashSet<string>();
            foreach (MoveSequence sequence in legal)
            {
                if (seenResults.Add(sequence.Result.Key())) unique.Add(sequence);
            }
            return unique;
        }

        private static void Search(BoardState board, Side mover, List<int> dice, List<Move> path, List<MoveSequence> found, HashSet<string> visited)
        {
            string state = board.Key() + "#" + string.Join(",", dice.OrderBy(d => d));
            if (!visited.Add(state)) return;

            bool movedAny = false;
            foreach (int die in dice.Distinct().ToList())
            {
                for (int from = BoardState.Bar; from >= 1; from--)
                {
                    if (!MoveRules.TryCreate(board, mover, from, die, out Move move)) continue;

                    movedAny = true;
                    BoardState next = board.Clone();
                    MoveRules.Apply(next, mover, move);

                    var remaining = new List<int>(dice);
                    remaining.Remove(die);
                    path.Add(move);

                    if (remaining.Count == 0 || next.HasWon(mover))
                    {
                        found.Add(new MoveSequence(path.ToArray(), next));
                    }
                    else
                    {
                        Search(next, mover, remaining, path, found, visited);
                    }

                    path.RemoveAt(path.Count - 1);
                }
            }

            if (!movedAny && path.Count > 0)
            {
                found.Add(new MoveSequence(path.ToArray(), board.Clone()));
            }
        }
    }
}
