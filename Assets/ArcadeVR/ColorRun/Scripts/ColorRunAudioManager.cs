using UnityEngine;

namespace ArcadeVR.ColorRun
{
    public static class ColorRunAudioManager
    {
        public static AudioClip LifeLost()
        {
            var data = new float[17640];
            for (int i=0;i<data.Length;i++)
            {
                float t = i / 44100f;
                data[i] = .42f*Mathf.Sin(2*Mathf.PI*(380*t-320*t*t))*Mathf.Sin(Mathf.PI*t/.4f);
            }
            var clip = AudioClip.Create("Life lost",data.Length,1,44100,false);
            clip.SetData(data,0);
            return clip;
        }

        public static AudioClip LevelComplete()
        {
            var data = new float[44100];
            float[] notes = {523.25f,659.25f,784,1046.5f};
            for (int i=0;i<data.Length;i++)
            {
                float t = i % 11025 / 44100f;
                data[i] = .32f * Mathf.Sin(2*Mathf.PI*notes[i/11025]*t)*Mathf.Sin(4*Mathf.PI*t);
            }
            var clip = AudioClip.Create("LevelComplete",data.Length,1,44100,false);
            clip.SetData(data,0);
            return clip;
        }
    }
}
