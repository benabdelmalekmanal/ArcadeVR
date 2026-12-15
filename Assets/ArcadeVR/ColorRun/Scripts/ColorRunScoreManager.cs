namespace ArcadeVR.ColorRun
{
    public sealed class ColorRunScoreManager
    {
        public readonly LifeManager Life;
        public LevelManager Level { get; private set; }
        public int Points { get; private set; }
        public int Total { get; private set; }
        public bool Completed => Points == Level.TargetScore;
        public bool Lost => Life.Lives == 0;

        readonly DifficultyManager settings;

        public ColorRunScoreManager(LifeManager life, DifficultyManager settings = null)
        {
            Life = life;
            this.settings = settings ?? new DifficultyManager();
            Restart();
        }

        public void Restart()
        {
            Life.Reset();
            Level = new LevelManager(settings);
            Points = Total = 0;
        }

        public void Next()
        {
            if (!Completed) return;
            Level.Next();
            Points = 0;
        }

        public bool Touch(DynamicColorController board, int cell, float time)
        {
            if (Lost || Completed) return false;
            if (Life.Hit(board.Red.Contains(cell) ? cell : -1,time)) return true;
            if (BluePointCollector.Take(board,cell))
            {
                Points++;
                Total++;
            }
            return false;
        }
    }
}
