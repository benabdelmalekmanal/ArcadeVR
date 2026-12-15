using System;
using System.Collections.Generic;
using System.Linq;

namespace ArcadeVR.ColorRun
{
    public static class ColorRunChecks
    {
        static void Check(bool ok,string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }

#if UNITY_EDITOR
        [UnityEditor.MenuItem("Tools/ArcadeVR/Test Color Run Rules")]
#endif
        public static void Run()
        {
            var settings = new DifficultyManager();
            const int size = 9;
            for (int cell=0;cell<81;cell++)
            for (int x=-1;x<=1;x++)
            for (int z=-1;z<=1;z++)
            {
                if (x==0 && z==0) continue;
                float length=(float)Math.Sqrt(x*x+z*z);
                int next=DynamicColorController.StepCell(cell,size,x/length,z/length);
                Check(next%size==Math.Clamp(cell%size+x,0,8) && next/size==Math.Clamp(cell/size+z,0,8),"Step bounds");
            }
            foreach (int level in new[]{1,2,3,4,5,6,7,8,9,10,20,100})
            for (int seed=0;seed<20;seed++)
            {
                var board = new DynamicColorController(size,seed,level,settings);
                int spawn=size/2*size+size/2;
                Check(board.Green.Contains(spawn),"Spawn");
                float[] expected={3f,2.8f,2.6f,2.4f,2.2f,2f,1.8f,1.6f,1.5f};
                Check(Math.Abs(settings.Interval(level)-expected[Math.Min(level,9)-1])<.0001f,"Interval");
                var exposed=new HashSet<int>();
                int moves=0;
                for (int i=0;i<size*size;i++)
                {
                    float center=(size-1)*.5f;
                    Check(DynamicColorController.CellAt((i%size-center)*1.2f,(i/size-center)*1.2f,1.2f,size)==i,"Tile center");
                }
                Check(DynamicColorController.CellAt(-size,0,1.2f,size)==-1 &&
                    DynamicColorController.CellAt(0,size,1.2f,size)==-1,"Outside floor");
                for (int tick=0;tick<40;tick++)
                {
                    var red=new HashSet<int>(board.Red);
                    var blue=new HashSet<int>(board.Blue);
                    var green=new HashSet<int>(board.Green);
                    var warned=new HashSet<int>(board.Next);
                    int player=(tick+seed*40)%81;
                    board.Advance(player);
                    exposed.UnionWith(board.Red);
                    Check(board.Red.SetEquals(warned),"Unannounced red");
                    if (!red.SetEquals(board.Red) && !blue.SetEquals(board.Blue) && !green.SetEquals(board.Green)) moves++;
                    Check(board.Blue.Count<board.Red.Count && board.Blue.Count<board.Green.Count,"Blue ratio");
                    Check(board.Blue.All(board.CanTarget) && board.Green.All(board.CanTarget) &&
                        board.Red.All(board.CanTarget) && board.Black.All(board.CanTarget) && !board.CanTarget(-1) && !board.CanTarget(81),"Target filter");
                    Check(board.Blue.All(a=>board.Blue.All(b=>a==b ||
                        Math.Abs(a%size-b%size)+Math.Abs(a/size-b/size)>=2)),"Blue spacing");
                    Check(board.Black.Any(a=>board.Red.Any(b=>
                        Math.Abs(a%size-b%size)+Math.Abs(a/size-b/size)==1)),"Black buffer");
                    Check(board.Red.Count==Math.Min(45,15+level*5) &&
                        board.Green.Count==Math.Max(19,49-5*level) && board.Black.Count==12 &&
                        board.Blue.Count==5,"Level distribution");
                    Check(!board.Blue.Contains(player),"Automatic collection");
                    int cell=board.Blue.First();
                    Check(BluePointCollector.Take(board,cell) && !BluePointCollector.Take(board,cell),"Duplicate");
                    int count=size*size;
                    Check(board.Red.Count==settings.Reds(count,level) && board.Blue.Count==5 &&
                        board.Black.Count==12 && board.Green.Count>0,"Counts");
                    Check(board.Red.Concat(board.Green).Concat(board.Blue).Concat(board.Black).Distinct().Count()==count &&
                        board.Red.Count+board.Green.Count+board.Blue.Count+board.Black.Count==count,"Partition");
                    Check(!board.Blue.Contains(cell),"Blue respawn");
                    int refuge=board.Green.First();
                    var seen=new HashSet<int>{refuge};
                    var q=new Queue<int>();
                    q.Enqueue(refuge);
                    while (q.Count>0)
                    {
                        int i=q.Dequeue();
                        void Visit(int n)
                        {
                            if (n>=0 && n<count && !board.Red.Contains(n) && seen.Add(n)) q.Enqueue(n);
                        }
                        if (i%size>0) Visit(i-1);
                        if (i%size<size-1) Visit(i+1);
                        Visit(i-size);
                        Visit(i+size);
                    }
                    Check(seen.Count+board.Red.Count==count && seen.IsSupersetOf(board.Blue) &&
                        seen.IsSupersetOf(board.Green),"Disconnected");
                    for (int i=0;i<count;i++)
                        Check((i%size>0 && seen.Contains(i-1)) || (i%size<size-1 && seen.Contains(i+1)) ||
                            seen.Contains(i-size) || seen.Contains(i+size),"No escape from "+i);
                }
                Check(moves>30,"Motion");
                Check(exposed.Contains(spawn),"Permanent refuge at spawn");
            }
            var life=new LifeManager();
            var run=new ColorRunScoreManager(life);
            var b=new DynamicColorController(9,17,1,settings);
            int r=b.Red.First(), other=b.Red.Last();
            run.Touch(b,b.Blue.First(),0);
            Check(run.Touch(b,r,1) && life.Lives==4 && run.Points==1,"Damage");
            Check(!run.Touch(b,other,2.99f) && !run.Touch(b,other,3.2f),"Immunity / continuous contact");
            for (int i=1;i<=4;i++)
            {
                run.Touch(b,-1,3*i);
                Check(run.Touch(b,r,3*i+1) && run.Lost==(i==4),"Life limit");
            }
            run.Restart();
            int total=0;
            for (int level=1;level<=8;level++)
            {
                b=new DynamicColorController(9,level,level,settings);
                if (level==1) run.Touch(b,b.Red.First(),0);
                int target=10+5*(level-1);
                Check(run.Points==0 && run.Total==total && life.Lives==4 && run.Level.TargetScore==target,"Carry");
                for (int i=1;i<=target;i++)
                {
                    int c=b.Blue.First();
                    run.Touch(b,c,i);
                    run.Touch(b,c,i);
                    Check(run.Points==i && run.Total==++total && run.Completed==(i==target),"Score");
                }
                run.Touch(b,b.Blue.First(),999);
                Check(run.Total==total,"Frozen");
                run.Next();
                if (level<=8) Check(settings.Interval(level+1)<settings.Interval(level),"Speed");
            }
            run.Restart();
            Check(run.Level.CurrentLevel==1 && run.Total==0 && run.Points==0 && life.Lives==5 && !life.Protected(0),"Restart");
#if UNITY_EDITOR
            UnityEngine.Debug.Log("Color Run rules passed");
#endif
        }
    }
}
