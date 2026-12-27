using System;
using UnityEngine;

namespace Winda
{
    [Serializable]
    public sealed class Ride
    {
        public string hour, guest, eventId, line, call;
        public int from, to;
    }

    [Serializable]
    public sealed class ShiftData { public Ride[] rides; }

    public sealed class NightShift : MonoBehaviour
    {
        enum Phase { Intro, Pickup, Dispatch, Closing, Returning, Moving, Opening, Arrived, Ringing, Phone, Morning }
        const float DoorTime = 1.45f;
        const int Telephone = 5;

        Phase phase;
        bool paused, muted, transfer, eventUsed;
        int level, rideIndex, selected = -1;
        float elapsed, duration, clock, strike, zoom = 1, zoomGoal = 1, glance, tilt, tipLife;
        Vector3 lastMouse;
        string caption, quickTip;
        float captionLife;
        LiftCabin cabin;
        Camera eye;
        HotelCamera effects;
        SoundDesk audioDesk;
        Ride[] rides;
        Ride Job => rides[rideIndex];
        bool CanPick => phase==Phase.Pickup || phase==Phase.Dispatch;
        bool InMenu => phase==Phase.Intro || phase==Phase.Morning || paused;
        int Expected => phase==Phase.Dispatch ? Job.from : Job.to;
        string Event => transfer?"normal":Job.eventId;
        float eventTime;
        bool vanish, looked, extra, privateCall;
        float gaze;
        const string SaveKey = "zmiennik.noc.v1";
        int Saved => PlayerPrefs.GetInt(SaveKey,-1);
        bool CanResume => phase==Phase.Intro && Saved>0 && Saved<rides.Length;
        readonly Color amber = new Color(1,.772f,.445f);
        readonly Color cream = new Color(1,.942f,.81f);

        void Awake()
        {
            var data = Resources.Load<TextAsset>("Data/night");
            if (data) rides = JsonUtility.FromJson<ShiftData>(data.text)?.rides;
            if (rides==null || rides.Length==0)
            {
                Debug.LogError("Nie znaleziono kursów w Resources/Data/night.json");
                enabled=false; return;
            }
            Application.targetFrameRate=120;
            AudioListener.volume=.8f;
            AudioListener.pause=false;
            eye=new GameObject("Oczy operatora").AddComponent<Camera>();
            eye.gameObject.tag="MainCamera";
            eye.transform.SetParent(transform,false);
            eye.gameObject.AddComponent<AudioListener>();
            eye.nearClipPlane=.03f; eye.farClipPlane=32;
            eye.clearFlags=CameraClearFlags.SolidColor;
            eye.backgroundColor=new Color(.025f,.021f,.017f);
            eye.allowHDR=false;
            eye.allowMSAA=true;
            cabin=new LiftCabin(transform);
            effects=eye.gameObject.AddComponent<HotelCamera>();
            effects.Install(cabin.mirror);
            audioDesk=new SoundDesk(transform);
            cabin.Open(0); cabin.Button(-1,-1);
            Frame(0);
        }

        void Change(Phase next)
        {
            phase=next; elapsed=0;
        }

        void Say(string line,float life=4.8f)
        {
            caption=line; captionLife=life;
        }

        void Hint(string text,float life=2.8f)
        {
            quickTip=text; tipLife=life;
        }

        void StartShift(bool fresh=false)
        {
            Pause(false);
            audioDesk.Reset();
            rideIndex=!fresh && CanResume ? Saved : 0;
            level=Job.from;
            selected=-1;
            clock=glance=tilt=strike=tipLife=captionLife=0;
            zoom=zoomGoal=1;
            eventUsed=vanish=transfer=false;
            cabin.HideGuest(); cabin.LeaveCase(false);
            cabin.Lamps(1,1); cabin.Reflection(null,0);
            cabin.Number(level); cabin.Hour(Job.hour); cabin.Landing(level); cabin.Ring(false,false);
            cabin.Open(0); cabin.Guest(Job.guest,false,Job.eventId=="normal");
            audioDesk.Play("bell"); audioDesk.Play("doors");
            transfer=true; Change(Phase.Opening);
            effects.fade=0;
        }

        void IntroJob()
        {
            transfer=false;
            eventUsed=vanish=false;
            cabin.Reflection(null,0); cabin.Lamps(1,1);
            cabin.Guest(Job.guest,false,Job.eventId=="normal");
            cabin.Hour(Job.hour);
            Change(Phase.Pickup);
            PlayerPrefs.SetInt(SaveKey,rideIndex);
            PlayerPrefs.Save();
            audioDesk.Speak(rideIndex);
            Say(Job.line);
            if (rideIndex==0) Hint("Kliknij przycisk piętra lub użyj klawiszy 0–4.",6);
        }

        void NextJob()
        {
            if (rideIndex+1==rides.Length)
            {
                cabin.Lamps(1,1); cabin.Reflection(null,0); captionLife=0;
                cabin.Hour("06:00"); Change(Phase.Morning);
                PlayerPrefs.DeleteKey(SaveKey);
                PlayerPrefs.Save();
                return;
            }
            ++rideIndex;
            if (level==Job.from)
            {
                audioDesk.Play("doors");
                Change(Phase.Returning);
            }
            else
            {
                Change(Phase.Dispatch);
                Hint(Destination(),6);
            }
        }

        string Destination()
        {
            if (phase==Phase.Ringing) return "Odbierz telefon  ·  Spacja";
            if (phase==Phase.Dispatch) return "Wezwanie  ·  "+Floor(Job.from);
            return Job.line;
        }

        static string Floor(int n) => n==0 ? "parter" : "piętro "+n;

        void Select(int option)
        {
            if (option==Telephone)
            {
                if (phase==Phase.Ringing)
                {
                    audioDesk.Play("pickup");
                    Change(Phase.Phone);
                    Say(Job.call,Mathf.Max(5,Job.call.Length*.082f));
                    tipLife=0;
                }
                else if (phase==Phase.Moving && elapsed>1 && elapsed<duration-2 && !privateCall)
                {
                    privateCall=true;
                    audioDesk.Play("pickup");
                    audioDesk.Play("line");
                    Say(rideIndex>2?"Wiem, że mnie widzisz.":"Słychać tylko szum.",2.7f);
                }
                else if (CanPick)
                {
                    audioDesk.Play("pickup"); Say(Destination());
                }
                else if (phase==Phase.Phone && elapsed>1.3f) { captionLife=0; NextJob(); }
                return;
            }
            if (phase==Phase.Ringing) { Hint(Destination()); return; }
            if (!CanPick || option<0 || option>4) return;
            audioDesk.Play("click");
            if (option==level) { Hint(Destination()); return; }
            transfer=phase==Phase.Dispatch;
            cabin.Reflection(null,0);
            cabin.Lamps(1,1);
            selected=option;
            captionLife=tipLife=0;
            eventTime=UnityEngine.Random.Range(.33f,.49f);
            audioDesk.Play("doors");
            Change(Phase.Closing);
        }

        void Depart()
        {
            cabin.Open(0); cabin.LeaveCase(false);
            cabin.HideGuest();
            cabin.Reflection(null,0); cabin.Lamps(1,1);
            if (!transfer)
            {
                if (!vanish) cabin.Guest(Job.guest,true,Job.eventId=="normal");
                if (Job.guest!="none" && !vanish) audioDesk.Play("step");
            }
            privateCall=looked=false;
            gaze=0;
            extra=!transfer && Event!="normal" && UnityEngine.Random.value<.42f;
            duration=2.1f+1.5f*Mathf.Abs(level-selected)+(!transfer && selected==Job.to ? 2.3f : 0);
            strike=.018f;
            Change(Phase.Moving);
        }

        void Watch(float dt,float progress)
        {
            if (transfer || selected!=Job.to || Event=="normal") return;
            if (extra && progress>.18f)
            {
                extra=false;
                string[] randomSounds={"step","breath","knock","electric"};
                audioDesk.Play(randomSounds[UnityEngine.Random.Range(0,randomSounds.Length)]);
            }
            if (looked) return;
            var ray=eye.ScreenPointToRay(Input.mousePosition);
            float t=(HotelCamera.GlassX-ray.origin.x)/Mathf.Max(ray.direction.x,.001f);
            var p=ray.GetPoint(t);
            bool sees = p.z>HotelCamera.GlassZ0 && p.z<HotelCamera.GlassZ1 && p.y>HotelCamera.GlassBottom && p.y<HotelCamera.GlassTop;
            gaze=sees ? gaze+dt : Mathf.Max(0,gaze-dt*3);
            if (gaze>1.3f && progress>.22f && progress<.81f)
            {
                looked=true;
                if (Event=="breath") cabin.Reflection("maidSmile",1);
                if (Event=="stare") Say("Dlaczego pan się tak na mnie patrzy?",3.1f);
            }
        }

        void Disturb(float progress)
        {
            if (transfer || progress<eventTime || selected!=Job.to) return;
            float since=(progress-eventTime)*duration;
            if (!eventUsed)
            {
                eventUsed=true;
                switch (Event)
                {
                    case "bag": case "smile": case "maidSmile": case "stare":
                        cabin.Reflection(Event=="bag"?"smile":Event,1);
                        audioDesk.Play("breath");
                        break;
                    case "vanishing":
                        audioDesk.Play("electric");
                        vanish=true; cabin.HideGuest(); break;
                    case "wrong": case "knock":
                        audioDesk.Play("knock"); strike=.044f; break;
                    case "breath": audioDesk.Play("breath"); break;
                    case "porter":
                        audioDesk.Play("shock"); cabin.Reflection("porter",1); break;
                    case "blackout": case "lights": audioDesk.Play("electric"); break;
                }
            }
            if (Event=="wrong" && progress<.88f) cabin.Number(progress<.65f?6:7);
            if (Event=="lights" || Event=="vanishing" || Event=="blackout" || Event=="porter")
            {
                float light = Event=="porter" ? .13f :
                    since<.8f ? .08f : since<.94f ? .51f:since<1.1f ? .14f:1;
                cabin.Lamps(light,1);
                effects.fade=Mathf.Max(effects.fade,(1-light)*(Event=="porter" ? .1f:.8f));
            }
        }

        void Arrive()
        {
            bool correct = selected==(transfer?Job.from:Job.to);
            level=selected;
            cabin.Number(level);
            int variant=0;
            if (correct)
            {
                if (Event=="crowd") variant=3;
                else if (Event=="lights") variant=1;
                else if (transfer && Job.eventId=="porter") variant=2;
            }
            cabin.Landing(level,variant);
            if (correct)
            {
                cabin.HideGuest();
                if (transfer) cabin.Guest(Job.guest,false,Job.eventId=="normal");
                else if (Event=="double") cabin.Guest(Job.guest,false);
                else if (Event=="bag") cabin.LeaveCase(true);
                if (Event=="bag" || Event=="porter")
                {
                    cabin.Lamps(.17f,.61f); cabin.Reflection("porter",1);
                }
                else { cabin.Lamps(1,1); cabin.Reflection(null,0); }
            }
            selected=-1;
            audioDesk.Play("bell");
            audioDesk.Play("doors"); strike=.014f;
            Change(Phase.Opening);
        }

        void EndOpening()
        {
            cabin.Open(1);
            if (level!=(transfer?Job.from:Job.to))
            {
                Change(transfer?Phase.Dispatch:Phase.Pickup);
                Say("To "+Floor(level)+". Kierunek: "+Floor(transfer?Job.from:Job.to)+".");
                return;
            }
            if (transfer) { IntroJob(); return; }
            if (Event=="bag" || Event=="crowd") audioDesk.Play("shock");
            else if (Event=="double")
            {
                audioDesk.Play("breath");
                Say("Dobry wieczór. Na drugie, proszę.",2.5f);
            }
            Change(Phase.Arrived);
        }

        void Step(float dt)
        {
            elapsed+=dt; clock+=dt; tipLife-=dt; captionLife-=dt;
            effects.clock=clock;
            effects.fade=0;
            switch (phase)
            {
                case Phase.Closing:
                    cabin.Open(1-Mathf.SmoothStep(0,1,elapsed/DoorTime));
                    effects.fade=Mathf.SmoothStep(0,1,(elapsed-DoorTime+.16f)/.22f);
                    if (elapsed>=DoorTime+.06f) Depart();
                    break;
                case Phase.Returning:
                    cabin.Open(1-Mathf.SmoothStep(0,1,elapsed/DoorTime));
                    if (elapsed>=DoorTime+.45f)
                    {
                        transfer=true;
                        cabin.HideGuest();
                        cabin.LeaveCase(false);
                        cabin.Reflection(null,0);
                        cabin.Lamps(1,1);
                        cabin.Landing(level,Job.eventId=="porter"?2:0);
                        cabin.Guest(Job.guest,false,Job.eventId=="normal");
                        audioDesk.Play("doors");
                        Change(Phase.Opening);
                    }
                    break;
                case Phase.Moving:
                    float progress=Mathf.Clamp01(elapsed/duration);
                    int n=Mathf.RoundToInt(Mathf.Lerp(level,selected,Mathf.SmoothStep(0,1,progress)));
                    cabin.Number(n);
                    effects.fade=1-Mathf.SmoothStep(0,1,Mathf.Min(elapsed,duration-elapsed)/.31f);
                    Watch(dt,progress);
                    Disturb(progress);
                    if (elapsed>=duration) Arrive();
                    break;
                case Phase.Opening:
                    effects.fade=1-Mathf.SmoothStep(0,1,elapsed/.28f);
                    cabin.Open(Mathf.SmoothStep(0,1,elapsed/DoorTime));
                    if (elapsed>=DoorTime) EndOpening();
                    break;
                case Phase.Arrived:
                    if (elapsed>2.6f)
                    {
                        if (string.IsNullOrEmpty(Job.call)) NextJob();
                        else Change(Phase.Ringing);
                    }
                    break;
                case Phase.Ringing:
                    if (elapsed>4) Hint(Destination(),.1f);
                    break;
                case Phase.Phone:
                    if (captionLife<=0) NextJob();
                    break;
                case Phase.Dispatch: case Phase.Pickup:
                    if (elapsed>8 && tipLife<=0) Hint("Kierunek  ·  "+Floor(Expected),2);
                    break;
            }
            cabin.Ring(phase==Phase.Ringing && elapsed%1.6f<.85f,phase==Phase.Phone);
            audioDesk.Update(dt,phase==Phase.Moving,phase==Phase.Ringing,phase==Phase.Phone);
        }

        void Frame(float dt)
        {
            float moving = phase==Phase.Moving ? 1f:0;
            strike=Mathf.MoveTowards(strike,0,.065f*dt);
            float rumble=moving*.0017f+strike;
            float dx=rumble*Mathf.Sin(87*clock);
            float dy=rumble*Mathf.Cos(54*clock);
            Vector3 eyePos = new Vector3(-.155f+dx,1.465f+dy+.004f*Mathf.Sin(clock*1.6f),-1.159f);
            zoom=Mathf.Lerp(zoom,zoomGoal,1-Mathf.Exp(-dt*12));
            float targetAspect=Mathf.Max(.60f,eye.aspect);
            eye.fieldOfView=Mathf.Clamp(Mathf.Rad2Deg*2*Mathf.Atan(1.16f/targetAspect)/zoom,31,96);
            eye.transform.SetPositionAndRotation(eyePos,Quaternion.Euler(4+tilt,18.8f+glance,dx*7));
            effects.DrawMirror(dt);
        }

        void Update()
        {
            if (Input.GetKeyDown(KeyCode.M)) { muted=!muted; AudioListener.volume=muted?0:.8f; }
            if (Input.GetKeyDown(KeyCode.Escape) && phase!=Phase.Intro && phase!=Phase.Morning) { Pause(!paused); return; }
            if (InMenu)
            {
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                {
                    if (paused) Pause(false); else StartShift();
                }
                return;
            }
            float dt=Mathf.Min(Time.deltaTime,.08f);
            if (Input.GetMouseButton(1) && !Input.GetMouseButtonDown(1))
            {
                Vector3 shift=Input.mousePosition-lastMouse;
                glance=Mathf.Clamp(glance+shift.x*100f/Screen.width,-119,113);
                tilt=Mathf.Clamp(tilt-shift.y*93f/Screen.height,-67,66);
            }
            lastMouse=Input.mousePosition;
            if (Input.GetMouseButtonDown(2) || Input.GetKeyDown(KeyCode.R))
            {
                glance=tilt=0; zoomGoal=1;
            }
            zoomGoal=Mathf.Clamp(zoomGoal+Input.mouseScrollDelta.y*.1f,1,1.75f);
            Step(dt);
            Frame(dt);
            int hot=cabin.Hit(eye.ScreenPointToRay(Input.mousePosition));
            cabin.Button(selected,CanPick?hot:-1);
            if (Input.GetMouseButtonDown(0)) Select(hot);
            if (Input.GetKeyDown(KeyCode.Space)) Select(Telephone);
            for (int i=0;i<5;i++)
                if (Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha0+i)) || Input.GetKeyDown((KeyCode)((int)KeyCode.Keypad0+i))) Select(i);
            if (Input.GetKeyDown(KeyCode.Tab) && CanPick) Say(Destination());
        }

        void Pause(bool value)
        {
            paused=value; AudioListener.pause=value;
        }

        void OnApplicationFocus(bool state)
        {
            if (!state && !InMenu && cabin!=null) Pause(true);
        }

        void OnDestroy()
        {
            AudioListener.pause=false;
            AudioListener.volume=1;
        }

        static void Shade(Rect r, float opacity)
        {
            GUI.color=new Color(.018f,.012f,.008f,opacity);
            GUI.DrawTexture(r,Texture2D.whiteTexture);
            GUI.color=Color.white;
        }

        static GUIStyle Text(int size,Color tint,bool bold=false)
        {
            var s=new GUIStyle(GUI.skin.label);
            s.alignment=TextAnchor.MiddleCenter;
            s.wordWrap=true;
            s.fontSize=size;
            s.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;
            s.normal.textColor=tint;
            return s;
        }

        void OnGUI()
        {
            if (cabin==null) return;
            float scale=Mathf.Min(Screen.width/1250f,Screen.height/720f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
            float w=Screen.width/scale,h=Screen.height/scale,mid=w*.5f;
            if (InMenu)
            {
                Shade(new Rect(0,0,w,h),.66f);
                float y=h*.42f;
                string heading = paused?"PAUZA":phase==Phase.Morning?"KONIEC ZMIANY":"Z M I E N N I K";
                GUI.Label(new Rect(0,y-133,w,42),phase==Phase.Morning?"06:00    /    RECEPCJA":"HOTEL    •    NOCNA ZMIANA    /    1995",Text(17,amber));
                GUI.Label(new Rect(0,y-97,w,94),heading,Text(65,cream,true));
                if (phase==Phase.Morning)
                    GUI.Label(new Rect(0,y+2,w,63),"Twój zmiennik już tu jest.",Text(24,cream));
                else
                {
                    GUI.Label(new Rect(0,y+2,w,49),"Klikaj przyciski pięter lub użyj 0–4.  Spacja odbiera telefon.",Text(21,cream));
                    GUI.Label(new Rect(0,y+52,w,40),"Przeciągnij PPM, aby się rozejrzeć.  Kółko przybliża widok.  R wyśrodkowuje.",Text(17,cream));
                }
                Rect action = new Rect(mid-175,y+119,350,68);
                Shade(action,.72f);
                string button = paused?"Wznów zmianę":phase==Phase.Morning?"Zagraj ponownie":
                    CanResume?"Kontynuuj od "+rides[Saved].hour:"Rozpocznij zmianę";
                if (GUI.Button(action,button,Text(25,action.Contains(UnityEngine.Event.current.mousePosition)?Color.white:amber,true)))
                {
                    if (paused) Pause(false); else StartShift();
                }
                if (CanResume && GUI.Button(new Rect(mid-175,y+191,350,48),"Nowa zmiana",Text(20,cream)))
                    StartShift(true);
                if (paused)
                {
                    if (GUI.Button(new Rect(mid-175,y+191,350,48),"Zakończ grę",Text(20,cream)))
                    {
                        #if UNITY_EDITOR
                        UnityEditor.EditorApplication.isPlaying = false;
                        #else
                        Application.Quit();
                        #endif
                    }
                }
                GUI.Label(new Rect(0,h-82,w,43),"Enter  ·  "+button+"       M  ·  Dźwięk "+(muted?"wyłączony":"włączony")+"       Esc  ·  Pauza",Text(16,cream));
                return;
            }
            if (captionLife>0 && !string.IsNullOrEmpty(caption))
            {
                Rect rect=new Rect(mid-468,h-140,936,74);
                Shade(rect,.74f);
                GUI.Label(rect,caption,Text(23,cream));
            }
            if (tipLife>0)
            {
                Rect rect = new Rect(mid-299,h-60,598,42);
                Shade(rect,.64f);
                GUI.Label(rect,quickTip,Text(18,amber));
            }
        }
    }
}
