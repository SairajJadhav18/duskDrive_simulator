using System;
using System.Collections.Generic;
using UnityEngine;

namespace DuskDrift
{
    public enum UpgradeKind { Engine = 0, Brakes = 1, Tyres = 2 }

    public class RewardLine
    {
        public string Label;
        public int Amount;
        public bool Highlight;
    }

    /// <summary>What a finished race paid, line by line, plus where the player stands afterwards.</summary>
    public class RaceReward
    {
        public readonly List<RewardLine> Lines = new List<RewardLine>();
        public int Total;
        public int StarsEarned;         // stars met this race (0-3)
        public int StarsBest;           // best ever on this track
        public int NewStars;
        public string NextName;         // cheapest thing still locked
        public int NextPrice;
        public float NextProgress;      // 0..1 of the price already in the wallet
        public int Wallet;
    }

    public class DailyChallenge
    {
        public int Id, Target, Reward, Slot;
        public string Text;
        public bool Done;
    }

    /// <summary>
    /// Everything that is kept between sessions: coins, unlocked cars and models, upgrades, stars per track,
    /// daily challenges and milestones. Coins are only ever earned by racing; nothing here is for sale for real money
    /// and nothing runs out, expires or punishes you for staying away.
    /// </summary>
    public static class Progress
    {
        const string K = "DuskDrift.P.";
        public const int MaxUpgrade = 3;
        public const int StarStyleGoal = 1200;

        static int wallet = -1;
        public static int Wallet { get { if (wallet < 0) wallet = PlayerPrefs.GetInt(K + "Wallet", 0); return wallet; } }

        static void SetWallet(int v) { wallet = Mathf.Max(0, v); PlayerPrefs.SetInt(K + "Wallet", wallet); }
        public static void Add(int n) { SetWallet(Wallet + n); PlayerPrefs.Save(); }
        public static bool CanAfford(int price) => Wallet >= price;

        static bool Spend(int price)
        {
            if (Wallet < price) return false;
            SetWallet(Wallet - price);
            PlayerPrefs.Save();
            return true;
        }

        // ------------------------------------------------------------ cars, models, upgrades

        public static int CarPrice(CarModel m) => m == CarModel.DuneBuggy ? 300 : (m == CarModel.Truck ? 600 : 0);
        public static bool CarOwned(CarModel m) => CarPrice(m) == 0 || PlayerPrefs.GetInt(K + "Car." + m, 0) == 1;
        public static bool BuyCar(CarModel m)
        {
            if (CarOwned(m)) return true;
            if (!Spend(CarPrice(m))) return false;
            PlayerPrefs.SetInt(K + "Car." + m, 1); PlayerPrefs.Save();
            return true;
        }

        static int ModelIndex(CarModel c, string artId) => Mathf.Max(0, Array.IndexOf(CarArtCatalog.ForClass(c), artId));
        public static int ModelPrice(CarModel c, string artId) { int i = ModelIndex(c, artId); return i == 0 ? 0 : (i == 1 ? 150 : 300); }
        public static bool ModelOwned(CarModel c, string artId) => ModelPrice(c, artId) == 0 || PlayerPrefs.GetInt(K + "Model." + artId, 0) == 1;
        public static bool BuyModel(CarModel c, string artId)
        {
            if (ModelOwned(c, artId)) return true;
            if (!Spend(ModelPrice(c, artId))) return false;
            PlayerPrefs.SetInt(K + "Model." + artId, 1); PlayerPrefs.Save();
            return true;
        }

        public static int UpgradeLevel(CarModel m, UpgradeKind u) => PlayerPrefs.GetInt(K + "Up." + m + "." + u, 0);
        public static int UpgradePrice(int level) => level >= MaxUpgrade ? 0 : 150 * (level + 1);
        public static bool BuyUpgrade(CarModel m, UpgradeKind u)
        {
            int lv = UpgradeLevel(m, u);
            if (lv >= MaxUpgrade || !Spend(UpgradePrice(lv))) return false;
            PlayerPrefs.SetInt(K + "Up." + m + "." + u, lv + 1); PlayerPrefs.Save();
            return true;
        }

        /// <summary>The cheapest car or model that is still locked, so there is always something close to aim for.</summary>
        public static bool NextUnlock(out string name, out int price)
        {
            name = null; price = int.MaxValue;
            for (int i = 0; i < CarSpec.Count; i++)
            {
                var m = (CarModel)i;
                if (!CarOwned(m) && CarPrice(m) < price) { price = CarPrice(m); name = CarSpec.Get(m).name; }
                foreach (var id in CarArtCatalog.ForClass(m))
                    if (CarOwned(m) && !ModelOwned(m, id) && ModelPrice(m, id) < price)
                    {
                        price = ModelPrice(m, id);
                        name = CarArtCatalog.Find(id)?.DisplayName ?? id;
                    }
            }
            return name != null;
        }

        // ------------------------------------------------------------ stars

        public static int Stars(LevelId l) => PlayerPrefs.GetInt(K + "Stars." + l, 0);

        public static string StarRule(int star)
        {
            switch (star)
            {
                case 1: return "Finish on the podium";
                case 2: return "Win the race";
                default: return "Win with " + StarStyleGoal + " style points";
            }
        }

        static int StarsFor(Racer p) => p.FinishPlace <= 0 || p.FinishPlace > 3 ? 0 : (p.FinishPlace > 1 ? 1 : (p.Style >= StarStyleGoal ? 3 : 2));

        // ------------------------------------------------------------ stats and milestones

        static int Stat(string k) => PlayerPrefs.GetInt(K + "Stat." + k, 0);
        static void AddStat(string k, int n) { if (n > 0) PlayerPrefs.SetInt(K + "Stat." + k, Stat(k) + n); }

        struct Milestone { public string Stat, Label; public int Goal, Reward; }
        static readonly Milestone[] Milestones =
        {
            new Milestone { Stat = "races", Goal = 1, Reward = 40, Label = "First race" },
            new Milestone { Stat = "wins", Goal = 1, Reward = 75, Label = "First win" },
            new Milestone { Stat = "near", Goal = 25, Reward = 50, Label = "25 near misses" },
            new Milestone { Stat = "drift", Goal = 25, Reward = 50, Label = "25 drifts" },
            new Milestone { Stat = "wins", Goal = 5, Reward = 150, Label = "5 wins" },
            new Milestone { Stat = "near", Goal = 100, Reward = 100, Label = "100 near misses" },
            new Milestone { Stat = "races", Goal = 25, Reward = 150, Label = "25 races" },
            new Milestone { Stat = "near", Goal = 250, Reward = 200, Label = "250 near misses" },
            new Milestone { Stat = "wins", Goal = 15, Reward = 250, Label = "15 wins" },
        };

        // ------------------------------------------------------------ daily challenges

        struct Template { public string Fmt, Metric; public int[] Targets; public bool IsPlace; }
        static readonly Template[] Templates =
        {
            new Template { Fmt = "Collect {0} coins in one race", Metric = "coins", Targets = new[] { 60, 100, 160 } },
            new Template { Fmt = "Make {0} near misses in one race", Metric = "near", Targets = new[] { 4, 7, 12 } },
            new Template { Fmt = "Drift {0} times in one race", Metric = "drift", Targets = new[] { 3, 5, 8 } },
            new Template { Fmt = "Overtake {0} times in one race", Metric = "overtake", Targets = new[] { 4, 7, 11 } },
            new Template { Fmt = "Smash {0} things with your shield", Metric = "smash", Targets = new[] { 2, 4, 6 } },
            new Template { Fmt = "Score {0} style points in one race", Metric = "style", Targets = new[] { 800, 1500, 2400 } },
            new Template { Fmt = "Finish in the top {0}", Metric = "place", Targets = new[] { 4, 2, 1 }, IsPlace = true },
        };
        static readonly int[] DailyRewards = { 60, 120, 200 };

        static string Today => DateTime.Now.ToString("yyyyMMdd");
        static DailyChallenge[] daily;
        static string dailyFor;

        /// <summary>Three goals for today, easy, medium and hard. Same for everyone on the same date, new at midnight.</summary>
        public static DailyChallenge[] Daily()
        {
            if (daily != null && dailyFor == Today) return daily;
            dailyFor = Today;
            int seed = int.Parse(dailyFor);
            var rng = new System.Random(seed);
            var picked = new List<int>();
            while (picked.Count < 3) { int t = rng.Next(Templates.Length); if (!picked.Contains(t)) picked.Add(t); }
            daily = new DailyChallenge[3];
            for (int i = 0; i < 3; i++)
            {
                var t = Templates[picked[i]];
                int target = t.Targets[i];
                daily[i] = new DailyChallenge
                {
                    Id = picked[i], Slot = i, Target = target, Reward = DailyRewards[i],
                    Text = string.Format(t.Fmt, target),
                    Done = PlayerPrefs.GetInt(K + "Daily." + dailyFor + "." + i, 0) == 1
                };
            }
            return daily;
        }

        static int Measure(string metric, RaceWorld w, Racer p)
        {
            int C(string k) => w.StyleCounts.TryGetValue(k, out var n) ? n : 0;
            switch (metric)
            {
                case "coins": return p.Coins;
                case "near": return C("NEAR MISS") + C("CLOSE CALL");
                case "drift": return C("DRIFT");
                case "overtake": return C("OVERTAKE");
                case "smash": return C("SMASH");
                case "style": return p.Style;
                default: return p.FinishPlace;      // place: lower is better
            }
        }

        // ------------------------------------------------------------ settling a race

        /// <summary>Pay out a finished race: place, coins, style, new stars, daily goals and milestones. Call once per race.</summary>
        public static RaceReward Settle(RaceWorld w, LevelId level)
        {
            var p = w.Player;
            var r = new RaceReward();
            void Line(string label, int amount, bool hi = false) { if (amount > 0) { r.Lines.Add(new RewardLine { Label = label, Amount = amount, Highlight = hi }); r.Total += amount; } }

            int place = Mathf.Max(1, p.FinishPlace);
            Line("FINISHED " + Ordinal(place), place == 1 ? 120 : (place == 2 ? 80 : (place == 3 ? 50 : 25)));
            Line("COINS x" + p.Coins, Mathf.Min(100, p.Coins / 4));
            Line("STYLE " + p.Style.ToString("N0"), Mathf.Min(80, p.Style / 25));

            // stars: a new best is worth a bonus, so every track is worth coming back to
            r.StarsEarned = StarsFor(p);
            int before = Stars(level);
            r.StarsBest = Mathf.Max(before, r.StarsEarned);
            r.NewStars = r.StarsBest - before;
            if (r.NewStars > 0) { PlayerPrefs.SetInt(K + "Stars." + level, r.StarsBest); Line(r.NewStars == 1 ? "NEW STAR" : "NEW STARS x" + r.NewStars, 100 * r.NewStars, true); }

            // lifetime stats and milestones
            int near = Measure("near", w, p);
            AddStat("races", 1); AddStat("wins", place == 1 ? 1 : 0); AddStat("near", near); AddStat("drift", Measure("drift", w, p));
            foreach (var m in Milestones)
            {
                string key = K + "MS." + m.Stat + "." + m.Goal;
                if (PlayerPrefs.GetInt(key, 0) == 0 && Stat(m.Stat) >= m.Goal)
                {
                    PlayerPrefs.SetInt(key, 1);
                    Line("MILESTONE: " + m.Label, m.Reward, true);
                }
            }

            // dailies
            foreach (var d in Daily())
            {
                if (d.Done) continue;
                var t = Templates[d.Id];
                int v = Measure(t.Metric, w, p);
                bool ok = t.IsPlace ? v > 0 && v <= d.Target : v >= d.Target;
                if (!ok) continue;
                d.Done = true;
                PlayerPrefs.SetInt(K + "Daily." + dailyFor + "." + d.Slot, 1);
                Line("DAILY: " + d.Text, d.Reward, true);
            }

            Add(r.Total);
            r.Wallet = Wallet;
            if (NextUnlock(out r.NextName, out r.NextPrice)) r.NextProgress = Mathf.Clamp01(Wallet / (float)r.NextPrice);
            return r;
        }

        public static string Ordinal(int n) => n == 1 ? "1ST" : n == 2 ? "2ND" : n == 3 ? "3RD" : n + "TH";
    }
}
