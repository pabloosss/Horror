using System.Collections.Generic;
using UnityEngine;

namespace Winda
{
    // What the operator writes down during one night. A line appears only after he has seen or
    // heard something, so an event in the mirror needs somebody who was looking at the glass.
    // The guest book and the report of the shift show the same list.
    sealed class NightLog
    {
        public readonly struct Entry
        {
            public readonly int Minute;
            public readonly string Text;
            public Entry(int minute, string text) { Minute = minute; Text = text; }
        }

        readonly List<Entry> entries = new List<Entry>();
        TestEvent kind, monster, ceiling;
        int ceilingAt;
        float ceilingSeen;
        bool seenFar, seenClose;
        int started, floor = -1, met, pass;
        float seen, stared, alive, dark, sight, reached;
        bool visitor, taken;
        string story;

        public int Count => entries.Count;
        public Entry this[int index] => entries[index];

        public void Begin(NightShift shift)
        {
            entries.Clear();
            kind = monster = ceiling = TestEvent.None;
            seen = stared = alive = dark = sight = reached = 0f;
            visitor = taken = false;
            floor = -1;
            story = null;
            if (shift != null) Add(shift.Minute, "Początek zmiany.");
        }

        // The second time he only wonders. After that he stops writing the same thing.
        void Add(int minute, string text, string same = null)
        {
            same ??= text;
            int before = entries.FindAll(e => e.Text.Contains(same)).Count;
            if (before < 2) entries.Add(new Entry(minute, before == 0 ? text : "I znowu. " + text));
        }

        // mirror: the operator stands at the glass. watching: he has the event on the landing in view.
        // spider: he can see the spider, here or in the glass.
        public void Tick(NightShift shift, Omen omen, bool mirror, bool watching, bool spider, float dt)
        {
            Cabin(shift, mirror, dt);
            Meeting(shift, spider, dt);
            Ceiling(shift, dt);
            Landing(shift, omen, watching, dt);
            string line = shift.SmallTalk;
            if (line == null || line == story) return;
            story = line;
            // The sentence he never finished belongs to the event.
            if (line != PassengerLines.Interrupted) Add(shift.Minute, $"{shift.Passenger.Name}: „{line}”");
        }

        void Cabin(NightShift shift, bool mirror, float dt)
        {
            var scare = shift.Scare;
            if (scare.Active)
            {
                if (kind != scare.Kind)
                {
                    kind = scare.Kind;
                    started = shift.Minute;
                    seen = 0f;
                }
                if (mirror || !RideScares.MirrorOnly(kind)) seen += dt;
            }
            else if (kind != TestEvent.None)
            {
                if (seen > .6f) Add(started, Say(kind));
                kind = TestEvent.None;
            }

            if (shift.Flicker.Visible)
            {
                if (stared == 0f) started = shift.Minute;
                if (mirror) stared += dt;
            }
            else if (!shift.Flicker.Planned)
            {
                if (stared > .15f) Add(started, Say(TestEvent.MirrorFlicker));
                stared = 0f;
            }
        }

        void Meeting(NightShift shift, bool visible, float dt)
        {
            var spider = shift.Spider;
            if (spider.Active && !spider.Preview)
            {
                if (monster == TestEvent.None)
                {
                    monster = spider.Kind;
                    pass = spider.Pass;
                    met = shift.Minute;
                    sight = reached = 0f;
                }
                if (visible) reached = Mathf.Max(reached, spider.Progress);
                if (SpiderNotes.Noticed(monster, spider.Progress, visible)) sight += dt;
                return;
            }
            if (monster != TestEvent.None && sight > .5f)
            {
                Add(met, SpiderNotes.Write(monster, pass, reached), SpiderNotes.First(monster, pass));
                taken |= monster == TestEvent.SpiderTake;
            }
            monster = TestEvent.None;
            if (!taken || !shift.Boarding || shift.Passenger.Id != GuestId.Marian) return;
            taken = false;
            Add(shift.Minute, SpiderNotes.Return);
        }

        // Looking away during Martwy punkt does not reveal what moved. The operator
        // notices the change of distance only if he saw both ends of the approach.
        void Ceiling(NightShift shift, float dt)
        {
            var encounter = shift.Odnoze;
            if (encounter.Active)
            {
                float p = encounter.Progress;
                if (!encounter.Watching || p < .08f || p > .90f) return;
                if (encounter.Kind == TestEvent.OdnozePry && (p < .2f || p > .86f) ||
                    encounter.Kind == TestEvent.OdnozeDrop && p < .31f ||
                    encounter.Kind == TestEvent.OdnozeFlee && p >= .36f && p <= .55f) return;
                if (ceiling == TestEvent.None)
                {
                    ceiling = encounter.Kind;
                    ceilingAt = shift.Minute;
                    ceilingSeen = 0f;
                    seenFar = seenClose = false;
                }
                ceilingSeen += dt;
                seenFar |= p <= OdnozeEvent.StopAt;
                seenClose |= ceiling switch
                {
                    TestEvent.OdnozeDead => p >= .46f && p <= .63f,
                    TestEvent.OdnozePry => p >= .33f && p <= .74f,
                    TestEvent.OdnozeFlee => p >= .70f && p <= .84f,
                    _ => p >= OdnozeEvent.RevealAt && p <= .78f
                };
                return;
            }
            if (ceiling == TestEvent.None) return;
            if (ceilingSeen > .5f)
            {
                string first = Say(ceiling);
                string later = !seenClose ? "" : ceiling switch
                {
                    TestEvent.OdnozeCeiling => " Opuściło łeb w moją stronę.",
                    TestEvent.OdnozeRush => " Skoczyło pod same drzwi.",
                    TestEvent.OdnozeBlind when seenFar => " Wystarczyło odwrócić wzrok i była tuż przy mnie.",
                    TestEvent.OdnozeDead when seenFar => " Myślałem, że nie żyje. Nagle obróciła się w moją stronę.",
                    TestEvent.OdnozePry => " Czyjeś palce rozsunęły skrzydła.",
                    TestEvent.OdnozeFlee when seenFar => " Już myślałem, że uciekło. Wróciło wprost na mnie.",
                    _ => ""
                };
                Add(ceilingAt, first + later, first);
            }
            ceiling = TestEvent.None;
        }

        void Landing(NightShift shift, Omen omen, bool watching, float dt)
        {
            if (omen.Painting > 0f || omen.Dark)
            {
                if (floor < 0) started = shift.Minute;
                floor = shift.Lift.Current;
                if (!watching) return;
                if (omen.Dark)
                {
                    if (omen.LampsOut > 0) dark += dt;
                    visitor |= omen.Place >= 1;
                }
                else alive += dt;
                return;
            }
            if (floor < 0) return;
            string where = floor == 0 ? "na parterze" : "na piętrze " + floor;
            if (dark > .8f)
                Add(started, $"Lampy {where} gasły jedna po drugiej." + (visitor ? " Ktoś szedł w stronę windy." : ""));
            else if (alive > .9f) Add(started, $"Obraz {where} się poruszył.");
            floor = -1;
            alive = dark = 0f;
            visitor = false;
        }

        // Only what could really be seen or heard, see CabinScares and MarianScares.
        internal static string Say(TestEvent id)
        {
            switch (id)
            {
                case TestEvent.MirrorFlicker: return "Światło zamigotało. W lustrze stał wtedy ktoś inny.";
                case TestEvent.RoofSteps: return "Kroki na dachu kabiny. Szły od drzwi do tylnej ściany.";
                case TestEvent.ExtraPassenger: return "W lustrze było nas troje. W kabinie tylko ja i Marian.";
                case TestEvent.Basement: return "Winda zjechała poniżej parteru. Ktoś tam zapukał do drzwi.";
                case TestEvent.GlassBreath: return "Lustro zaparowało, jakby ktoś chuchnął z drugiej strony.";
                case TestEvent.Blackout: return "Zgasło światło. Gdy wróciło, Marian stał tuż przede mną.";
                case TestEvent.BehindYou: return "Marian urwał w pół zdania. Patrzył na coś za moimi plecami.";
                case TestEvent.MirrorDelay: return "Odbicie Mariana spóźniało się za jego ruchami.";
                case TestEvent.RoguePanel: return "Przyciski zapalały się same, od zera do siódemki.";
                case TestEvent.OdnozeCeiling: return "Coś trzymało się ścian tuż pod sufitem.";
                case TestEvent.OdnozeRush: return "Coś czepiało się pazurami ścian korytarza.";
                case TestEvent.OdnozeBlind: return "Pod sufitem wisiała biała czaszka.";
                case TestEvent.OdnozeDead: return "Z sufitu zwisała głowa.";
                case TestEvent.OdnozePry: return "W szczelinie drzwi coś się poruszyło.";
                case TestEvent.OdnozeDrop: return "Tuż nad progiem opuścił się na mnie biały łeb.";
                case TestEvent.OdnozeFlee: return "W korytarzu mignęły mi długie łapy.";
                case TestEvent.OdnozeMirror: return "W lustrze coś trzymało się sufitu kabiny. Jechało z nami.";
                case TestEvent.OdnozeWatcher: return "Nie miało oczu, ale śledziło każdy mój ruch.";
                default: return null;
            }
        }

        // Handwriting on paper. The newest lines stay when the page is full.
        public void Draw(Rect area, int size)
        {
            float time = 2.75f * size, width = area.width - time, gap = .16f * size, used = 0f;
            int first = entries.Count;
            while (first > 0)
            {
                float next = Ui.Tall(entries[first - 1].Text, size, width, Ui.Hand) + gap;
                if (used + next > area.height) break;
                used += next;
                --first;
            }
            float y = area.y;
            for (int i = first; i < entries.Count; ++i)
            {
                var entry = entries[i];
                float height = Ui.Tall(entry.Text, size, width, Ui.Hand);
                Ui.Label(new Rect(area.x, y, time, height), NightShift.Clock(entry.Minute), size, Ui.Fade(Ui.Pen, .72f), TextAnchor.UpperLeft, Ui.Hand);
                Ui.Label(new Rect(area.x + time, y, width, height), entry.Text, size, Ui.Pen, TextAnchor.UpperLeft, Ui.Hand, true);
                y += height + gap;
            }
        }
    }
}
