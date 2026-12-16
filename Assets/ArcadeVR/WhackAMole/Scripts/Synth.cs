using UnityEngine;

namespace ArcadeVR.WhackAMole
{
    public sealed class Synth
    {
        readonly AudioSource music,fx;
        readonly AudioClip[] clips;
        public Synth(GameObject host)
        {
            fx=host.AddComponent<AudioSource>();
            music=host.AddComponent<AudioSource>();
            clips=new[]{
                Tune(.064f,530,820), Tune(.068f,660,880,1320),
                Tune(.09f,185,110), Tune(.105f,440,554,659,880),
                Tune(.15f,440,554,659,880,659,880,1109,1320),
                Tune(.19f,330,294,233,165),
                Tune(.19f,220,440,554,659,330,554,440,0,185,370,440,554,277,440,370,0,
                    147,294,370,440,220,370,440,554,165,330,415,494,247,494,659,0)};
            music.clip=clips[6];
            music.loop=true;
            music.volume=.14f;
            music.Play();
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
        public void Play(int id)=>fx.PlayOneShot(clips[id]);
        bool paused;
        public void Pause(bool value)
        {
            if(paused==value) return;
            paused=value;
            if(value){ music.Pause(); fx.Pause(); }
            else { music.UnPause(); fx.UnPause(); }
        }
        public void Dispose(){ foreach(var clip in clips) Object.Destroy(clip); }
    }
}
