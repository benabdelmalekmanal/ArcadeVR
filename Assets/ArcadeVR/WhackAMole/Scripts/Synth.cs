using UnityEngine;

namespace ArcadeVR.WhackAMole
{
    public enum Cue { Bonk, Reward, Error, Complete, Victory, GameOver, LifeLost, NextLevel, Confirm, Sparkle }

    public sealed class Synth
    {
        readonly AudioSource music,fx,ui;
        readonly AudioClip[] clips;
        readonly AudioClip fallback;
        static AudioSource Channel(Transform parent,string name,float volume)
        {
            var source=ArcadeRoom.Group(parent,name,Vector3.zero).gameObject.AddComponent<AudioSource>();
            source.playOnAwake=false;
            source.volume=volume;
            source.spatialBlend=0;
            return source;
        }

        public Synth(WhackAMoleGameManager game)
        {
            music=Channel(game.transform,"Background Music",game.musicVolume);
            fx=Channel(game.transform,"Sound Effects",game.effectsVolume);
            ui=Channel(game.transform,"UI Sounds",game.uiVolume);
            music.priority=32;
            clips=new[]{
                Bonk(), Tune(.068f,660,880,1320),
                Tune(.075f,196,139), Tune(.105f,440,554,659,880,1109,1320),
                Tune(.15f,440,554,659,880,659,880,1109,1320,0,988,1109,1320,1760),
                Tune(.19f,330,294,233,165), Tune(.105f,392,0,294,196),
                Tune(.075f,523,784,1047), Tune(.038f,720,1080),
                Tune(.045f,1760,2217,2637,3520,2637,3520)};
            for(int i=0;i<clips.Length;i++) clips[i].name=((Cue)i).ToString();
            if(!game.backgroundMusic)
                fallback=Tune(.19f,220,440,554,659,330,554,440,0,185,370,440,554,277,440,370,0,
                    147,294,370,440,220,370,440,554,165,330,415,494,247,494,659,0);
            music.clip=game.backgroundMusic ? game.backgroundMusic : fallback;
            music.loop=true;
        }
        public void Begin()
        {
            fx.Stop();
            music.Stop();
            music.Play();
        }
        public void Stop()=>music.Stop();
        public void Pause(bool paused)
        {
            if(paused) music.Pause();
            else music.UnPause();
        }
        public void Confirm()=>ui.PlayOneShot(clips[(int)Cue.Confirm],.75f);
        public void Play(Cue cue)
        {
            fx.PlayOneShot(clips[(int)cue],cue==Cue.Sparkle ? .28f : .68f);
        }
        static AudioClip Bonk()
        {
            const int rate=22050;
            var data=new float[rate/8];
            for(int i=0;i<data.Length;i++)
            {
                float t=(float)i/rate;
                float phase=2*Mathf.PI*(160*t+6*(1-Mathf.Exp(-85*t)));
                data[i]=.52f*Mathf.Sin(phase)*Mathf.Exp(-32*t);
            }
            var clip=AudioClip.Create("Bonk",data.Length,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }
        static AudioClip Tune(float step,params float[] notes)
        {
            const int rate=22050;
            int length=(int)(step*rate);
            var data=new float[notes.Length*length];
            for(int i=0;i<data.Length;i++)
            {
                float t=(float)(i%length)/length;
                float phase=2*Mathf.PI*notes[i/length]*(i%length)/rate;
                data[i]=(.4f*Mathf.Sin(phase)+.08f*Mathf.Sin(phase*2))*Mathf.Min(1,t*30)*(1-t)*(1-t);
            }
            var clip=AudioClip.Create("Pulse",data.Length,1,rate,false);
            clip.SetData(data,0);
            return clip;
        }
        public void Dispose()
        {
            foreach(var clip in clips) Object.Destroy(clip);
            if(fallback) Object.Destroy(fallback);
        }
    }
}
