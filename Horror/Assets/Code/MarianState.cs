using System;

namespace Winda
{
    public enum MarianMood { Cheerful, Thoughtful, Tired, Nervous, Irritated, Sad }

    // One instance per shift. Manual previews never overwrite the night's history.
    public sealed class MarianState
    {
        static readonly string[] Names =
            { "Pogodny", "Zamyślony", "Zmęczony", "Nerwowy", "Rozdrażniony", "Smutny" };

        readonly Random random;
        readonly MarianMood initial;
        int mood = -1, minute, topic = -1, returnTrip = -1;
        float fatigue = -1f;

        public MarianMood Mood => mood < 0 ? initial : (MarianMood)mood;
        public float Fatigue => fatigue >= 0f ? fatigue :
            Math.Min(1f, (initial == MarianMood.Tired ? .38f : .06f) + minute / 520f + Trips * .025f);
        public string MoodText => Names[(int)Mood];
        public string FatigueText => Fatigue < .23f ? "Wypoczęty" : Fatigue < .49f ? "Lekko zmęczony"
                                   : Fatigue < .78f ? "Zmęczony" : "Bardzo zmęczony";
        public int Trips { get; private set; }
        public int Mistakes { get; private set; }
        internal int RideMistakes { get; private set; }
        internal bool LastRideWrong { get; private set; }

        internal MarianState(int seed)
        {
            random = new Random(seed);
            initial = (MarianMood)random.Next(Names.Length);
        }

        public void Override(int mood, float fatigue)
        {
            this.mood = mood >= 0 && mood < Names.Length ? mood : -1;
            this.fatigue = fatigue >= 0f ? Math.Min(fatigue, 1f) : -1f;
        }

        internal void UpdateClock(int minutes) => minute = minutes;

        internal void WrongFloor()
        {
            ++Mistakes;
            ++RideMistakes;
        }

        internal void Arrive()
        {
            ++Trips;
            LastRideWrong = RideMistakes > 0;
            RideMistakes = 0;
        }

        // Only a long ride leaves time between the request and the doors.
        // On the return leg he can finish a story he actually started upstairs.
        internal string Conversation(int from, int to)
        {
            if (Trips < 2 || RideMistakes > 0 || LastRideWrong) return null;
            if (from == 7 && to == 2 && Trips == returnTrip)
            {
                returnTrip = -1;
                return PassengerLines.MarianStory(topic, true);
            }
            if (from != 2 || to != 7) return null;
            float chance = Mood switch
            {
                MarianMood.Cheerful => .74f,
                MarianMood.Thoughtful => .47f,
                MarianMood.Nervous => .22f,
                MarianMood.Sad => .18f,
                MarianMood.Tired => .14f,
                _ => .06f
            };
            if (random.NextDouble() >= chance * (1f - .55f * Fatigue)) return null;
            int next = Mood == MarianMood.Cheerful ? 0 : Mood == MarianMood.Thoughtful ? 1 : 2;
            if (next == topic) next = (topic + 1 + random.Next(2)) % 3;
            topic = next;
            returnTrip = Trips + 1;
            return PassengerLines.MarianStory(topic, false);
        }
    }
}
