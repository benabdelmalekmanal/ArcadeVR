using System;

namespace ArcadeVR.ColorRun
{
    public sealed class LevelManager
    {
        readonly int initial, increment;
        public int CurrentLevel { get; private set; } = 1;
        public int TargetScore => initial + (CurrentLevel - 1) * increment;

        public LevelManager(DifficultyManager settings)
        {
            initial = Math.Max(1,settings.firstTarget);
            increment = Math.Max(1,settings.targetIncrement);
        }

        public void Next() => CurrentLevel++;
    }
}
