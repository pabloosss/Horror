using UnityEngine;

namespace Winda
{
    // Keep only the floor reminder after the passenger finishes speaking.
    sealed class RidePrompt
    {
        readonly GUIContent content = new GUIContent();
        GUIStyle style;
        string request, reminder, controls, returnView, key, call;
        string sentence, quoted;

        string Quote(string line)
        {
            if (sentence != line)
            {
                sentence = line;
                quoted = line == PassengerLines.Interrupted ? "„Wie pan, ja chyba…”" : $"„{line}”";
            }
            return quoted;
        }

        int previous = -1, previousLine = -1, lastCall = -1;
        PassengerProfile previousGuest;
        NightShift previousShift;
        int previousMistakes = -1;
        int previousTrip = -1;

        public void Draw(NightShift shift, LiftMotion lift, bool focused, string warning = null)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (warning != null) Caption(Quote(warning), .845f, 1f, true);
            else if (shift.SmallTalk != null) Caption(Quote(shift.SmallTalk), .845f, 1f, true);
            if (shift.Requesting)
            {
                int mistakes = shift.MarianState?.Mistakes ?? 0;
                if (previousShift != shift || previousMistakes != mistakes ||
                    previous != shift.Destination || previousLine != shift.Line ||
                    previousGuest != shift.Passenger || previousTrip != shift.Completed)
                {
                    previousShift = shift;
                    previousMistakes = mistakes;
                    previousGuest = shift.Passenger;
                    previousTrip = shift.Completed;
                    previous = shift.Destination;
                    previousLine = shift.Line;
                    request = $"„{shift.Request(false)}”";
                    reminder = $"„{shift.Request(true)}”";
                    key = $"[ {previous} ]   " + (previous == 0 ? "Parter" : "Piętro " + previous);
                    controls = key + "     ·     [ F ]   Lustro";
                    returnView = key + "     ·     [ R ]   Drzwi";
                }
                if (warning == null && shift.WaitingReminder) Caption(Quote(shift.WaitingLine), .845f, 1f, true);
                else if (warning == null && shift.Speaking) Caption(shift.WrongStop ? reminder : request, .845f, 1f, true);
                Caption(shift.Completed == 0 ? (focused ? returnView : controls) : key, .90f, .75f, false);
            }
            else if (warning == null && shift.SayingThanks)
                Caption(Quote(shift.Thanks), .845f, 1f, true);
            else if (shift.AnsweringCall && lift.State == LiftMotion.Phase.Moving)
            {
                if (lastCall != lift.Target)
                {
                    lastCall = lift.Target;
                    call = lastCall == 0 ? "Wezwanie z parteru" : $"Wezwanie z piętra {lastCall}";
                }
                Caption(call, .895f, .78f, false);
            }
        }

        void Caption(string text, float y, float scale, bool dialogue)
        {
            if (style == null) style = new GUIStyle(GUI.skin.label)
                { alignment = TextAnchor.MiddleCenter, padding = new RectOffset(), wordWrap = false };
            style.fontSize = Mathf.Clamp(Mathf.RoundToInt(Screen.height * .026f * scale), 12, 38);
            content.text = text;
            float width = style.CalcSize(content).x;
            if (width > Screen.width * .9f)
                style.fontSize = Mathf.Max(8, Mathf.FloorToInt(style.fontSize * Screen.width * .9f / width));
            float height = style.fontSize * 1.65f;
            float span = Mathf.Min(Screen.width, style.CalcSize(content).x + height);
            var box = new Rect((Screen.width - span) * .5f, Screen.height * y - height * .5f, span, height);
            var tint = GUI.color;
            GUI.color = new Color(.025f, .024f, .02f, .79f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = tint;
            style.normal.textColor = dialogue ? new Color(1f, .96f, .87f) : new Color(.93f, .8f, .56f);
            GUI.Label(box, content, style);
        }
    }
}
