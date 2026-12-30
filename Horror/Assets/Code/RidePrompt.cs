using UnityEngine;

namespace Winda
{
    // Subtitles with the name of the speaker and one line of help under them. The first ride
    // teaches the keys. Later the line only reminds of the floor when the ride card is hidden.
    sealed class RidePrompt
    {
        string request, reminder, floor, doors, keys, call;
        string sentence, quoted;
        int previous = -1, previousLine = -1, lastCall = -1;
        PassengerProfile previousGuest;
        NightShift previousShift;
        int previousMistakes = -1;
        int previousTrip = -1;

        string Quote(string line)
        {
            if (sentence != line)
            {
                sentence = line;
                quoted = line == PassengerLines.Interrupted ? "„Wie pan, ja chyba…”" : $"„{line}”";
            }
            return quoted;
        }

        public void Draw(NightShift shift, LiftMotion lift, bool focused, bool card, string warning = null)
        {
            if (Event.current.type != EventType.Repaint) return;
            Ui.Space();
            string name = shift.Passenger.Name;
            // A warning about the monster replaces everything else he was going to say.
            string said = warning ?? shift.SmallTalk;
            if (said != null) Subtitle(name, Quote(said), card);
            if (shift.Requesting)
            {
                Remember(shift);
                if (warning == null && shift.WaitingReminder) Subtitle(name, Quote(shift.WaitingLine), card);
                else if (warning == null && shift.Speaking) Subtitle(name, shift.WrongStop ? reminder : request, card);
                bool first = shift.Completed == 0;
                if (first) Help(focused ? doors : keys, card);
                else if (focused || !card) Help(floor, card);
            }
            else if (warning == null && shift.SayingThanks) Subtitle(name, Quote(shift.Thanks), card);
            else if (!card && shift.AnsweringCall && lift.State == LiftMotion.Phase.Moving)
            {
                if (lastCall != lift.Target)
                {
                    lastCall = lift.Target;
                    call = lastCall == 0 ? "Wezwanie z parteru" : $"Wezwanie z piętra {lastCall}";
                }
                Help(call, card);
            }
        }

        // Preloading, subtitles and playback use the same wording. Build it once per request.
        void Remember(NightShift shift)
        {
            int mistakes = shift.MarianState?.Mistakes ?? 0;
            if (previousShift == shift && previousMistakes == mistakes && previous == shift.Destination &&
                previousLine == shift.Line && previousGuest == shift.Passenger && previousTrip == shift.Completed) return;
            previousShift = shift;
            previousMistakes = mistakes;
            previousGuest = shift.Passenger;
            previousTrip = shift.Completed;
            previous = shift.Destination;
            previousLine = shift.Line;
            request = $"„{shift.Request(false)}”";
            reminder = $"„{shift.Request(true)}”";
            floor = $"[ {previous} ]   " + (previous == 0 ? "Parter" : "Piętro " + previous);
            doors = floor + "     ·     [ R ]   Drzwi";
            keys = floor + "     ·     [ F ]   Lustro     ·     [ G ]   Księga gości";
        }

        // The middle of the window, or a bit further to the right when the card is in the way.
        static float Centre(float width, bool card)
        {
            float centre = .5f * Ui.Width, half = .5f * width + 26f;
            if (card) centre = Mathf.Max(centre, RideCard.Right + half);
            return Mathf.Min(centre, Mathf.Max(.5f * Ui.Width, Ui.Width - half));
        }

        static void Subtitle(string name, string line, bool card)
        {
            float free = Ui.Width - (card ? RideCard.Right : 0f) - 80f;
            int size = Mathf.RoundToInt(31f * GameSettings.Subtitles);
            float width = Ui.Measure(line, size);
            if (width > free)
            {
                size = Mathf.Max(14, Mathf.FloorToInt(size * free / width));
                width = Ui.Measure(line, size);
            }
            float centre = Centre(width, card), row = 1.42f * size, label = Mathf.Max(18f, .66f * size), y = 936f - row;
            float span = Mathf.Max(width + 5f * size, 420f);
            Ui.Fill(new Rect(centre - .5f * span, y - 1.35f * label - 8f, span, row + 1.35f * label + 18f), Ui.Fade(Ui.Night, .74f), Ui.Band);
            Ui.Write(new Rect(centre - .5f * span, y - 1.35f * label, span, 1.4f * label), name, Mathf.RoundToInt(label), Ui.Gold, TextAnchor.MiddleCenter);
            Ui.Write(new Rect(centre - .5f * span, y, span, row), line, size, Ui.Ink, TextAnchor.MiddleCenter);
        }

        static void Help(string line, bool card)
        {
            int size = Mathf.RoundToInt(22f * Mathf.Lerp(1f, GameSettings.Subtitles, .6f));
            float width = Ui.Measure(line, size), centre = Centre(width, card), span = width + 6f * size;
            Ui.Fill(new Rect(centre - .5f * span, 962f, span, 2f * size), Ui.Fade(Ui.Night, .60f), Ui.Band);
            Ui.Write(new Rect(centre - .5f * span, 962f, span, 2f * size), line, size, Ui.Fade(Ui.Gold, .92f), TextAnchor.MiddleCenter);
        }
    }
}
