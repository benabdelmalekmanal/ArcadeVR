using System;

namespace ArcadeVR.ColorRun
{
    [Serializable]
    public class DifficultyManager
    {
        public float initialInterval = 3, minimumInterval = 1.5f, secondsPerLevel = .2f;
        public float warning = 1.15f, fade = .32f;
        public int initialReds = 20, redIncrement = 5, maximumReds = 45;
        public int blackTiles = 12, minimumGreens = 19;
        public int firstTarget = 10, targetIncrement = 5;
        public float baseAngle = .42f, extraAngle = .055f, angleVariation = .2f;
        public const int BlueCount = 5;

        public float Interval(int level) => Math.Max(Math.Max(1.1f,minimumInterval),
            initialInterval - Math.Max(0,level-1)*Math.Max(0,secondsPerLevel));

        public int Reds(int count,int level)
        {
            int cap = Math.Min(45,Math.Min(maximumReds,count-BlueCount-Blacks(count)-Math.Max(19,minimumGreens)));
            return Math.Clamp(initialReds + Math.Min(5,Math.Max(0,level-1))*Math.Max(0,redIncrement),6,Math.Max(6,cap));
        }

        public int Blacks(int count) => Math.Clamp(blackTiles,1,count-BlueCount-19-6);
    }
}
