namespace ArcadeVR.ColorRun
{
    [System.Serializable]
    public class LifeManager
    {
        public float immunitySeconds = 2;
        public int Lives { get; private set; } = 5;
        float protectedUntil;
        int contact = -1;
        public bool Protected(float time) => time < protectedUntil;

        public void Reset()
        {
            Lives = 5;
            protectedUntil = 0;
            contact = -1;
        }

        public bool Hit(int redCell, float time)
        {
            if (contact == redCell) return false;
            contact = redCell;
            if (redCell < 0 || Protected(time) || Lives == 0) return false;
            Lives--;
            protectedUntil = time + System.Math.Max(0,immunitySeconds);
            return true;
        }
    }
}
