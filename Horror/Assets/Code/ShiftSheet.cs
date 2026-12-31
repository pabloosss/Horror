using UnityEngine;

namespace Winda
{
    // The report of the shift that lies next to the pause menu: the hour, the rides, where every
    // guest is and what the operator has written down so far.
    sealed class ShiftSheet
    {
        const float W = 560f, H = 748f, Margin = 44f;
        const int Photos = 3, Rows = 6;
        Texture2D paper;
        Texture2D[] photos;

        // centre: middle of the free part of the window. The sheet slides in from below.
        public void Draw(NightShift shift, NightLog log, float centre, float room, float age)
        {
            if (shift == null) return;
            if (photos == null)
            {
                paper = Resources.Load<Texture2D>("Ksiega/Kartka");
                photos = new Texture2D[PassengerRoster.Sorted.Count];
                for (int i = 0; i < photos.Length; ++i) photos[i] = Ui.Portrait(PassengerRoster.Sorted[i].Name);
            }
            float enter = Ui.Ease((age - .12f) / .5f), size = Mathf.Min(1.18f, (room - 40f) / W);
            if (enter <= 0f || size < .55f) return;
            float scale = Ui.Scale, y = .5f * (Ui.Height - H * size) + 70f * (1f - enter);
            Ui.Space(new Vector2((centre - .5f * W * size) * scale, y * scale), size * scale);
            var before = Ui.Tilt(1.1f + 2.4f * (1f - enter), new Vector2(.5f * W, .5f * H));
            Page(shift, log);
            GUI.matrix = before;
            Ui.Space();
        }

        void Page(NightShift shift, NightLog log)
        {
            Ui.Fill(new Rect(5f, 9f, W, H), new Color(0f, 0f, 0f, .38f));
            Ui.Fill(new Rect(0f, 0f, W, H), paper ? Color.white : new Color(.87f, .81f, .67f), paper);
            const float right = W - Margin, width = W - 2f * Margin;
            Ui.Label(new Rect(Margin, 34f, width, 22f), "HOTEL POLONEZ", 16, Ui.Red);
            Ui.Label(new Rect(Margin, 34f, width, 22f), "RECEPCJA", 16, Ui.Red, TextAnchor.MiddleRight);
            Ui.Label(new Rect(Margin - 1f, 58f, width, 56f), "Raport nocnej zmiany", 42, Ui.Print, TextAnchor.MiddleLeft, Ui.Serif);
            Ui.Fill(new Rect(Margin, 121f, width, 2f), Ui.Red);

            Figure(Margin, "GODZINA", NightShift.Clock(shift.Minute));
            Figure(Margin + 168f, "KURSY", shift.Completed.ToString());
            Figure(Margin + 308f, "POMYŁKI", shift.Mistakes.ToString());
            Rule(204f);

            var profiles = PassengerRoster.Sorted;
            float y = 216f;
            if (profiles.Count <= Photos)
                for (int i = 0; i < profiles.Count; ++i, y += 78f)
                {
                    bool rides = shift.Drives(profiles[i].Id);
                    float ink = rides ? 1f : .45f;
                    Ui.Photo(new Rect(Margin + 2f, y, 52f, 65f), photos[i], ink);
                    Ui.Label(new Rect(Margin + 74f, y - 1f, 300f, 38f), profiles[i].Name, 29, Ui.Fade(Ui.Print, ink), TextAnchor.MiddleLeft, Ui.Serif);
                    Ui.Label(new Rect(Margin + 75f, y + 36f, 380f, 24f), shift.Note(profiles[i].Id), 17, Ui.Fade(Ui.Pen, rides ? 1f : .6f));
                    Ui.Label(new Rect(right - 100f, y, 100f, 36f), profiles[i].Room.ToString(), 22, Ui.Fade(Ui.Red, ink), TextAnchor.MiddleRight);
                }
            else
            {
                // A longer list has no photographs and only those who ride tonight.
                int row = 0;
                foreach (var guest in profiles)
                {
                    if (!shift.Drives(guest.Id) || row == Rows) continue;
                    Ui.Label(new Rect(Margin + 2f, y, 150f, 34f), guest.Name, 24, Ui.Print, TextAnchor.MiddleLeft, Ui.Serif);
                    Ui.Label(new Rect(Margin + 150f, y, 330f, 34f), shift.Note(guest.Id), 16, Ui.Pen, TextAnchor.MiddleRight);
                    y += 39f;
                    ++row;
                }
            }
            Rule(y + 1f);
            Ui.Label(new Rect(Margin, y + 14f, width, 22f), "ZAPISKI Z TEJ NOCY", 16, Ui.Red);
            log.Draw(new Rect(Margin, y + 43f, width, H - y - 72f), 26);
        }

        static void Figure(float x, string name, string value)
        {
            Ui.Label(new Rect(x, 132f, 160f, 22f), name, 15, Ui.Red);
            Ui.Label(new Rect(x + 2f, 150f, 160f, 48f), value, 43, Ui.Pen, TextAnchor.MiddleLeft, Ui.Hand);
        }

        static void Rule(float y) => Ui.Fill(new Rect(Margin, y, W - 2f * Margin, 1f), new Color(.28f, .22f, .13f, .45f));
    }
}
