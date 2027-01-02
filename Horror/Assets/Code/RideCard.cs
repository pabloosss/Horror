using UnityEngine;

namespace Winda
{
    // The slip of the current ride in the corner: who is in the lift, where he wants to go, where
    // the lift is and who else is calling. It only repeats what a lift operator already knows.
    // Before the doors open nobody knows who called, so the photograph is still blank.
    sealed class RideCard
    {
        const float Left = 44f, Bottom = 40f, PhotoWidth = 112f, PhotoHeight = 140f, TextLeft = Left + PhotoWidth + 26f, Step = 46f;
        // Everything ends before this place, measured from the left edge of the window.
        public const float Right = TextLeft + 8f * Step + 14f;
        const float SlideTime = .38f, ToastTime = 4.6f;
        const string Unknown = "Nieznany";

        float shown, slide, ridden, called, company, toast = 99f;
        int noted;
        // What the situation calls for and what the card still shows while the photograph changes.
        string wanted, name, status, face, title, line, clock;
        Color tone, ink;
        Texture2D photo, blank;
        string loaded;
        int key = int.MinValue, minute = -1;

        // The card covers its corner, so the subtitles keep away from it.
        public bool Visible => shown > .3f;

        public void Clear()
        {
            shown = slide = ridden = called = company = 0f;
            noted = 0;
            toast = 99f;
            wanted = name = status = face = title = line = null;
            key = int.MinValue;
        }

        // lamp is the light in the cabin, 1 when nothing is wrong with it.
        public void Tick(NightShift shift, NightLog log, bool mirror, float lamp, float dt)
        {
            Read(shift);
            bool moving = shift.Lift.State == LiftMotion.Phase.Moving;
            ridden = moving ? ridden + dt : 0f;
            called += dt;
            // It steps back during a quiet ride and almost leaves when something happens in the cabin.
            // With the doors open the floor stays readable, because leaving is one of the ways out.
            var scare = shift.Scare;
            var spider = shift.Spider;
            bool strange = scare.Active || spider.Active || shift.Odnoze.Active, shared = spider.Active && spider.Kind == TestEvent.SpiderPassenger && !spider.Preview;
            bool wrong = scare.Is(TestEvent.Basement) || scare.Is(TestEvent.RoguePanel) || shared;
            float goal = !GameSettings.RideCard || mirror ? 0f : wrong ? 1f :
                strange ? (shift.Requesting ? .82f : .22f) : ridden > 3.2f ? .58f : 1f;
            goal *= Mathf.SmoothStep(0f, 1f, 2.2f * lamp);
            shown = Mathf.MoveTowards(shown, goal, dt / (goal > shown ? .45f : .24f));

            // The old photograph leaves before the next one comes in.
            if (face != wanted)
            {
                slide = face == null ? 0f : Mathf.MoveTowards(slide, 0f, dt / .2f);
                if (slide <= 0f) face = wanted;
            }
            else slide = Mathf.MoveTowards(slide, face == null ? 0f : 1f, dt / SlideTime);
            // Somebody else has boarded behind the passenger. Nobody has a photograph of him.
            bool two = shared && spider.Boarding >= 1f && spider.Leaving < .3f;
            company = Mathf.MoveTowards(company, two ? 1f : 0f, dt / (two ? 1.3f : .4f));
            if (face == wanted)
            {
                title = name;
                line = status;
                ink = tone;
            }

            if (log.Count < noted) noted = log.Count;
            if (log.Count > noted && !strange && !mirror)
            {
                // The first line only opens the shift.
                if (log.Count > 1) toast = 0f;
                noted = log.Count;
            }
            toast += dt;
        }

        static string Place(int floor) => floor == 0 ? "parter" : "piętro " + floor;

        // Strings change only together with the situation, not in every frame.
        void Read(NightShift shift)
        {
            var lift = shift.Lift;
            bool late = shift.WrongStop && !shift.Speaking, astray = shift.Aboard && !shift.Requesting && lift.Target != shift.Destination;
            int now = ((((shift.Completed * 32 + (int)shift.Passenger.Id) * 8 + shift.Destination) * 8 + lift.Target) * 8 +
                (shift.AnsweringCall ? 1 : shift.Boarding ? 2 : shift.Aboard ? 3 : shift.Leaving ? 4 : 5)) * 8 +
                (shift.Requesting ? 1 : 0) + (shift.WrongStop ? 2 : 0) + (late ? 4 : 0);
            if (now == key) return;
            key = now;
            var guest = shift.Passenger;
            tone = Ui.Gold;
            if (shift.AnsweringCall)
            {
                wanted = Unknown;
                name = "Wezwanie";
                status = lift.Target == 0 ? "Parter" : "Piętro " + lift.Target;
                called = 0f;
            }
            else if (shift.Boarding || shift.Aboard || shift.Leaving)
            {
                wanted = guest.Name;
                name = guest.Name;
                status = shift.Boarding ? "Wsiada" : shift.Leaving ? "Wysiada" :
                    shift.WrongStop ? "Nie tutaj. Prosi: " + Place(shift.Destination) :
                    shift.Requesting ? "Prosi: " + Place(shift.Destination) :
                    astray ? "Miało być: " + Place(shift.Destination) : "W drodze: " + Place(shift.Destination);
                if (shift.WrongStop && !late || astray) tone = Ui.Alarm;
                else if (shift.Boarding || shift.Leaving) tone = Ui.Muted;
            }
            else wanted = null;
        }

        public void Draw(NightShift shift)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (shown <= .01f) return;
            Ui.Space();
            float floor = Ui.Height - Bottom, top = floor - PhotoHeight;
            Ui.Fill(new Rect(0f, Ui.Height - 430f, 860f, 430f), Ui.Fade(Ui.Night, .90f * shown), Ui.Corner);
            Floors(shift, floor);

            if (minute != shift.Minute || clock == null)
            {
                minute = shift.Minute;
                clock = NightShift.Clock(minute);
            }
            Ui.Write(new Rect(TextLeft + 4f * Step, top - 2f, 4f * Step - 6f, 40f), clock, 25, Ui.Fade(Ui.Muted, shown), TextAnchor.MiddleRight);

            float open = Ui.Ease(slide), alpha = shown * Mathf.Clamp01(slide * 1.6f), x = (1f - open) * -46f;
            if (alpha > 0f && face != null)
            {
                if (loaded != face)
                {
                    loaded = face;
                    photo = Ui.Portrait(face);
                }
                if (company > 0f)
                {
                    if (!blank) blank = Ui.Portrait(Unknown);
                    var behind = new Rect(Left + x + 9f, top - 68f * Ui.Ease(company), PhotoWidth, PhotoHeight);
                    var straight = Ui.Tilt(3.6f, behind.center);
                    Ui.Photo(behind, blank, alpha * Mathf.Clamp01(5f * company));
                    GUI.matrix = straight;
                }
                var frame = new Rect(Left + x, top, PhotoWidth, PhotoHeight);
                var before = Ui.Tilt(-2.4f - 7f * (1f - open), frame.center);
                Ui.Photo(frame, photo, alpha);
                GUI.matrix = before;
                Ui.Write(new Rect(TextLeft + .4f * x, top - 6f, 300f, 46f), title, 37, Ui.Fade(Ui.Ink, alpha));
                Ui.Write(new Rect(TextLeft + .4f * x, top + 39f, 420f, 32f), line, 23, Ui.Fade(ink, alpha));
            }

            float news = Mathf.Min(Ui.Ease(toast / .35f), Mathf.Clamp01((ToastTime - toast) / .8f));
            if (news > 0f)
                Ui.Write(new Rect(Left, top - 58f + 10f * (1f - news), 520f, 32f), "Nowy zapisek w księdze     [ G ]", 21, Ui.Fade(Ui.Ink, .9f * news * shown));
        }

        // The panel of the lift in miniature. The arrow follows the cabin, a small lamp marks a call.
        void Floors(NightShift shift, float floor)
        {
            var lift = shift.Lift;
            float y = floor - 60f, size = Step - 3f;
            bool still = lift.State == LiftMotion.Phase.Open || lift.State == LiftMotion.Phase.Closed;
            int panel = shift.Scare.FalseFloor;
            // While the passenger waits for the button, his floor breathes.
            float pulse = GameSettings.CalmFlicker ? .7f : .62f + .38f * Mathf.Cos(5.2f * shift.WaitingSeconds);
            for (int i = 0; i < lift.Count; ++i)
            {
                float lit = panel >= 0 ? (i <= panel ? 1f : 0f) :
                    shift.Requesting && i == shift.Destination ? pulse : !still && i == lift.Target ? 1f : 0f;
                float x = TextLeft + Step * i;
                Ui.Button(new Rect(x, y, size, size), i, lit, shown * (lit > 0f ? 1f : .62f));
                if (shift.Called(i))
                {
                    float glow = GameSettings.CalmFlicker ? .85f : .6f + .4f * Mathf.Sin(3.4f * called + i);
                    Ui.Fill(new Rect(x + .5f * size - 11f, y - 21f, 22f, 22f), Ui.Fade(Ui.Alarm, shown * glow), Ui.Spot);
                }
            }
            // Below the lobby the arrow leaves the scale.
            float at = TextLeft + .5f * size + Step * Mathf.Max(lift.Storey, -.62f);
            Ui.Fill(new Rect(at - 9f, y + size + 3f, 18f, 11f), Ui.Fade(Ui.Gold, shown), Ui.Arrow);
        }
    }
}
