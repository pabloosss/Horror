using UnityEngine;

namespace Winda
{
    // Keep dialogue on screen until the operator responds, including a return
    // from the mirror. No labels over faces or markers on the reflection.
    sealed class RidePrompt
    {
        readonly GUIContent content = new GUIContent();
        GUIStyle style;
        string request, reminder, controls, returnView, call;
        int previous = -1, previousLine = -1, lastCall = -1;

        public void Draw(NightShift shift, LiftMotion lift, bool focused)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (shift.Requesting)
            {
                if (previous != shift.Destination || previousLine != shift.Line)
                {
                    previous = shift.Destination;
                    previousLine = shift.Line;
                    request = $"„{PassengerLines.Request(previous, previousLine, false)}”";
                    reminder = $"„{PassengerLines.Request(previous, previousLine, true)}”";
                    string key = $"[ {previous} ]   " + (previous == 0 ? "Parter" : "Piętro " + previous);
                    controls = key + "     ·     [ F ]   Lustro";
                    returnView = key + "     ·     [ R ]   Drzwi";
                }
                Caption(shift.WrongStop ? reminder : request, .845f, 1f, true);
                Caption(focused ? returnView : controls, .90f, .75f, false);
            }
            else if (shift.SuggestSkip)
                Caption("[ 0–4 ]   Wybierz inne piętro, żeby odjechać", .945f, .75f, false);
            else if (shift.SayingThanks)
                Caption($"„{PassengerLines.Thanks(shift.Line)}”", .845f, 1f, true);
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

        public void DrawEcho(ButtonEchoCue echo, bool focused)
        {
            if (Event.current.type != EventType.Repaint || echo.Time < .65f || echo.Closing >= 0f) return;
            if (focused) Caption("[ R ]   Drzwi", .91f, .75f, false);
            else if (echo.Count == 0)
                Caption("[ 0–4 ]   Naciśnij przycisk lub zachowaj ciszę", .91f, .75f, false);
            else if (echo.Accepting)
                Caption("[ 0–4 ]   Wystukaj rytm", .91f, .75f, false);
        }

        public void DrawListenerTest(BusinessCue cue, LiftMotion lift)
        {
            if (Event.current.type != EventType.Repaint || lift.State != LiftMotion.Phase.Open) return;
            if (cue.State == BusinessCue.Phase.Riding && cue.Asked)
                Caption($"„{PassengerLines.Request(cue.Destination, 0, false)}”", .845f, 1f, true);
            else if (cue.State == BusinessCue.Phase.Exiting && cue.Time < 1.8f)
                Caption($"„{PassengerLines.Thanks(0)}”", .845f, 1f, true);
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
