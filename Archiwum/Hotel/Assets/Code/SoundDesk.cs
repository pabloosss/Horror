using UnityEngine;
using System.Collections.Generic;

namespace Winda
{
    internal sealed class SoundDesk
    {
        readonly Dictionary<string,AudioClip> clips = new Dictionary<string,AudioClip>();
        readonly Transform holder;
        readonly AudioSource motor, room, ring, line, fx, voice;
        AudioClip Load(string id)
        {
            if (!clips.TryGetValue(id,out var clip))
                clips[id]=clip=Resources.Load<AudioClip>("Audio/"+id);
            return clip;
        }
        AudioSource Add(string id=null)
        {
            var s=holder.gameObject.AddComponent<AudioSource>();
            s.playOnAwake=false;
            s.spatialBlend=0;
            if (id!=null) { s.loop=true; s.clip=Load(id); }
            return s;
        }

        public SoundDesk(Transform root)
        {
            holder=root;
            room=Add("room"); ring=Add("ring"); motor=Add("motor"); line=Add("line");
            fx=Add(); voice=Add(); motor.volume=0;
            foreach (var s in new[]{"doors","bell","click","pickup","knock","breath","electric","shock","step"}) Load(s);
            Live(room,true);
        }

        public void Play(string id)
        {
            var clip=Load(id);
            if (clip) fx.PlayOneShot(clip);
        }

        public void Speak(int index)
        {
            voice.Stop();
            var clip=Load("guest"+index.ToString("00"));
            if (clip) voice.PlayOneShot(clip);
        }

        static void Live(AudioSource src,bool enabled)
        {
            if (!src.clip) return;
            if (enabled && !src.isPlaying) src.Play();
            if (!enabled && src.isPlaying) src.Stop();
        }

        public void Update(float delta,bool running,bool ringing,bool onCall)
        {
            motor.volume=Mathf.MoveTowards(motor.volume,running?1:0,delta*3.4f);
            Live(motor,motor.volume>.001f);
            Live(ring,ringing);
            Live(line,onCall);
            room.volume=Mathf.MoveTowards(room.volume,voice.isPlaying||onCall ? .55f:1,delta*3);
        }

        public void Reset()
        {
            voice.Stop(); fx.Stop();
            Live(motor,false); Live(line,false); Live(ring,false);
            motor.volume=0;
        }
    }
}
