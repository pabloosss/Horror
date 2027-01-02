using System;

namespace Winda
{
    // What may happen on one ride. Painting, DarkHall, Odnoze and Spider begin at an open door, the others
    // between the floors. Shock is the strong part of the cabin events, see RideScares.Major.
    [Flags]
    public enum Beat
    {
        Calm = 0, Painting = 1, DarkHall = 2, Spider = 4, Flicker = 8, Cabin = 16, Shock = 32,
        Odnoze = 64, Landing = Painting | DarkHall, Journey = Flicker | Cabin | Shock
    }

    // The only place that decides when the night frightens and when it lets go. It speaks once per
    // ride, when the passenger asks for his floor. The paintings, the lamps, the cabin and the spider
    // only choose how to carry it out. It uses no Unity, so whole nights can be tried in a moment:
    // Hotel → Sprawdź tempo straszenia.
    public sealed class ScareDirector
    {
        readonly struct Rule
        {
            public readonly Beat Beat;
            // Share in the choice at 22:00 and at 4:00.
            public readonly float Early, Late;
            // First minute of the night, rides before the same kind may come back, calm rides after it.
            public readonly int From, Gap, Rest;
            public Rule(Beat beat, float early, float late, int from, int gap, int rest)
            {
                Beat = beat;
                Early = early;
                Late = late;
                From = from;
                Gap = gap;
                Rest = rest;
            }
        }

        // The whole balance of the night. The first hours are quiet, the strong events come later.
        static readonly Rule[] Rules =
        {
            new Rule(Beat.Painting, 3.4f, 2.2f,  0, 2, 0),
            new Rule(Beat.Flicker,  1.5f, 1.2f,  0, 3, 0),
            new Rule(Beat.Cabin,    2.0f, 1.6f,  0, 2, 0),
            new Rule(Beat.Spider,   2.2f, 3.6f, 30, 3, 1),
            new Rule(Beat.DarkHall, 0.8f, 1.6f, 60, 6, 2),
            new Rule(Beat.Shock,    0.8f, 2.0f, 90, 4, 2),
            new Rule(Beat.Odnoze,   1.1f, 2.0f, 60, 6, 1)
        };
        // Chance of an event after 0, 1, 2 and 3 calm rides, at 22:00 and at 4:00. After three it is certain.
        static readonly float[] Evening = { .2f, .6f, .8f, 1f }, Dawn = { .5f, .8f, .95f, 1f };
        public const int LongestCalm = 3, LongestRow = 2, StrongRest = 2;
        const float Night = 360f;

        readonly Random random;
        readonly int[] seen = new int[Rules.Length];
        int calm, row, rest, minute;
        float pace = 5f;
        bool heavy;

        // The same number gives the same night.
        public int Seed { get; }
        // Multiplies the chance: 0 without events, 1 for an ordinary night. The rests between them stay.
        public float Intensity { get; set; } = 1f;
        public int Trip { get; private set; } = -1;
        public Beat Choice { get; private set; }
        // The event has begun, so it cannot be moved or repeated on this ride.
        public bool Played { get; private set; }
        // What the landing should do, as long as it has not done it yet.
        public Beat Landing => Played ? Beat.Calm : Choice & Beat.Landing;
        public bool Wants(Beat beat) => Choice == beat;
        // The longest wait for something on the landing. A quick operator must not miss it every time.
        public float Patience => Math.Max(.8f, Math.Min(LongestWait, .8f * pace));
        public const float LongestWait = 4.8f;

        public ScareDirector(int seed)
        {
            Seed = seed;
            random = new Random(seed);
            for (int i = 0; i < seen.Length; ++i) seen[i] = -Rules[i].Gap;
        }

        // Every system draws its own details from the same night.
        internal Random Fork() => new Random(random.Next());

        // pursued: the spider has begun a series and follows the lift from stop to stop.
        internal void Plan(int trip, int minute, Beat possible, bool pursued)
        {
            Close();
            Trip = trip;
            this.minute = minute;
            Choice = Beat.Calm;
            Played = heavy = false;
            if (pursued) { Choice = Beat.Spider; return; }
            // The first ride is for learning the buttons.
            if (trip == 0 || rest > 0 || row >= LongestRow) return;
            float here = Sum(possible), anywhere = Sum((Beat)~0);
            if (here <= 0f) return;
            int quiet = Math.Min(calm, LongestCalm);
            float chance = Evening[quiet] + (Dawn[quiet] - Evening[quiet]) * Late;
            // With a guest who meets only paintings the director waits for a better moment, but not for long.
            if (calm < LongestCalm) chance *= .5f + .5f * here / anywhere;
            if (random.NextDouble() < chance * Intensity) Choice = Pick(possible);
        }

        // The last ride counts by what really happened, not by what was planned.
        void Close()
        {
            if (Trip < 0) return;
            if (!Played)
            {
                ++calm;
                row = 0;
                if (rest > 0) --rest;
                return;
            }
            calm = 0;
            ++row;
            for (int i = 0; i < Rules.Length; ++i)
            {
                if (Rules[i].Beat != Choice) continue;
                seen[i] = Trip;
                rest = heavy ? Math.Max(Rules[i].Rest, StrongRest) : Rules[i].Rest;
            }
        }

        float Late => Math.Min(1f, minute / Night);

        // The longer something has not been seen, the more it is worth.
        float Weight(int i, Beat possible)
        {
            var rule = Rules[i];
            int since = Trip - seen[i];
            if ((possible & rule.Beat) == 0 || minute < rule.From || since < rule.Gap) return 0f;
            float weight = (rule.Early + (rule.Late - rule.Early) * Late) * Math.Min(3f, (float)since / rule.Gap);
            return (rule.Beat & (Beat.Landing | Beat.Odnoze)) != 0 ? weight * Math.Min(1f, pace / 3f) : weight;
        }

        float Sum(Beat possible)
        {
            float sum = 0f;
            for (int i = 0; i < Rules.Length; ++i) sum += Weight(i, possible);
            return sum;
        }

        Beat Pick(Beat possible)
        {
            float total = 0f;
            var choice = Beat.Calm;
            for (int i = 0; i < Rules.Length; ++i)
            {
                float weight = Weight(i, possible);
                total += weight;
                if (weight > 0f && random.NextDouble() * total < weight) choice = Rules[i].Beat;
            }
            return choice;
        }

        // The right button was pressed after `waited` seconds. Returns what the journey has to bring.
        // Something that had no time to begin at the door turns into an event on the way.
        internal Beat Depart(Beat possible, float waited)
        {
            pace += .4f * (Math.Min(waited, 12f) - pace);
            possible &= Beat.Journey;
            if (Played || Choice == Beat.Calm || possible == Beat.Calm) return Beat.Calm;
            if ((Choice & possible) != 0) return Choice;
            var other = Pick(possible);
            if (other == Beat.Calm) return Beat.Calm;
            return Choice = other;
        }

        // An event of this ride can be seen or heard. strong: the night needs a longer rest after it.
        public void Happened(bool strong = false)
        {
            if (Choice != Beat.Calm) Played = true;
            heavy |= strong;
        }

        // One line for the Unity console.
        public string Report => $"Reżyser nocy {Seed}, kurs {Trip + 1}, {NightShift.Clock(minute)}: {Name(Choice)}" +
            (calm > 0 ? $", wcześniej spokojnych kursów {calm}." : ".");

        static string Name(Beat beat)
        {
            switch (beat)
            {
                case Beat.Painting: return "żywy obraz";
                case Beat.DarkHall: return "gasnący korytarz";
                case Beat.Spider: return "Pająk";
                case Beat.Odnoze: return "Odnóże";
                case Beat.Flicker: return "migotanie światła";
                case Beat.Cabin: return "zdarzenie w kabinie";
                case Beat.Shock: return "mocne zdarzenie w kabinie";
                default: return "spokojny kurs";
            }
        }
    }
}
