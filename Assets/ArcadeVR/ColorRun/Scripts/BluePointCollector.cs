namespace ArcadeVR.ColorRun
{
    public static class BluePointCollector
    {
        public static bool Take(DynamicColorController board, int cell)
        {
            if (!board.Blue.Contains(cell)) return false;
            board.Respawn(cell);
            return true;
        }
    }
}
