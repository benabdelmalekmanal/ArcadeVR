using System;
using System.Collections.Generic;

namespace ArcadeVR.ColorRun
{
    public sealed class DynamicColorController
    {
        public readonly int Size;
        public readonly HashSet<int> Green = new HashSet<int>();
        public readonly HashSet<int> Blue = new HashSet<int>();
        public readonly HashSet<int> Black = new HashSet<int>();
        public readonly HashSet<int> Red = new HashSet<int>();
        public readonly HashSet<int> Next = new HashSet<int>();
        readonly Random random;
        readonly int[] order;
        readonly double[] weight;
        readonly int reds, blacks, level;
        readonly DifficultyManager settings;
        int wave;
        double angle;
        int spin;
        int Count => Size*Size;

        public DynamicColorController(int size,int seed,int level,DifficultyManager settings,int spawn=-1)
        {
            Size=size;
            this.settings=settings;
            this.level=level;
            random=new Random(seed);
            angle=random.NextDouble()*2*Math.PI;
            spin=random.Next(2)==0 ? 1 : -1;
            order=new int[Count];
            weight=new double[Count];
            for (int i=0;i<Count;i++) order[i]=i;
            reds=settings.Reds(Count,level);
            blacks=settings.Blacks(Count);
            if (spawn<0) spawn=size/2*size+size/2;
            Plan(0,spawn);
            Advance(spawn);
        }

        // Three walkable lanes joined by two bridges. Every remaining square
        // shares an edge with a lane, even at maximum density.
        void Plan(double radius,int spawn=-1)
        {
            bool vertical = (wave++ & 1) == 0;
            int bridgeA = random.Next(1,Size-1);
            int bridgeB = random.Next(1,Size-1);
            double phase = angle + radius/Size;
            // Detour around a different crossing on each wave. Without this, the
            // intersections of the horizontal and vertical lanes never turn red.
            int crossing = (wave+2)%9;
            int cutX = 1+3*(crossing%3), cutY = 1+3*(crossing/3);
            if (bridgeA==cutX) bridgeA=cutX+1;
            if (bridgeB==cutX) bridgeB=cutX+1;
            foreach (int i in order)
            {
                int x = vertical ? i/Size : i%Size;
                int y = vertical ? i%Size : i/Size;
                bool lane = y%3==1 || (y==Size-1 && y%3==0);
                bool bridge = y>1 && y<Size-1 && x==(y<4 ? bridgeA : bridgeB);
                // Offset wave fronts distribute red across both sides of each lane.
                bool detour = Math.Abs(x-cutX)<=1 && y==cutY-1 ||
                    (x==cutX || x==cutX+1) && y==cutY+1;
                weight[i] = i==spawn ? -100 : x==cutX && y==cutY ? 100 :
                    lane || bridge || detour ? -100 :
                    Math.Sin(phase+x*.91+y*.61)+Math.Cos(phase*1.4-y*1.31+x*.38)+random.NextDouble()*.35;
            }
            Array.Sort(order,(a,b)=>weight[b].CompareTo(weight[a]));
            Next.Clear();
            for (int j=0;j<reds;j++) Next.Add(order[j]);
        }

        int Separation(int a,int b)
        {
            int x=a%Size-b%Size, z=a/Size-b/Size;
            return x*x+z*z;
        }

        int PickBlue(int excluded)
        {
            int best=-1;
            double max=-1;
            foreach (int i in order)
            {
                if (i==excluded || Red.Contains(i) || Blue.Contains(i)) continue;
                int gap=Count*2;
                foreach (int other in Blue) gap=Math.Min(gap,Separation(i,other));
                double value=gap*(.65+random.NextDouble()*.35);
                if (value>max) { max=value; best=i; }
            }
            return best;
        }

        public void Respawn(int cell)
        {
            int next=PickBlue(cell);
            Blue.Remove(cell);
            Blue.Add(next);
            if (Green.Remove(next)) Green.Add(cell);
            else { Black.Remove(next); Black.Add(cell); }
        }

        public void Advance(int player)
        {
            Red.Clear();
            Red.UnionWith(Next);
            Green.Clear();
            Black.Clear();
            Blue.Clear();
            while (Blue.Count<DifficultyManager.BlueCount) Blue.Add(PickBlue(player));

            // Spend the inactive tiles on a buffer along the red perimeter.
            foreach (int i in order)
            {
                if (Red.Contains(i) || Blue.Contains(i)) continue;
                int gap=Count*2;
                foreach (int r in Red) gap=Math.Min(gap,Separation(i,r));
                weight[i]=gap+random.NextDouble()*.5;
            }
            Array.Sort(order,(a,b)=>weight[a].CompareTo(weight[b]));
            foreach (int i in order)
            {
                if (Red.Contains(i) || Blue.Contains(i)) continue;
                if (i!=player && Black.Count<blacks) Black.Add(i);
                else Green.Add(i);
            }
            if (random.Next(16)<Math.Min(level,4)) spin=-spin;
            for (int attempt=0;attempt<6;attempt++)
            {
                angle+=spin*(settings.baseAngle+random.NextDouble()*settings.angleVariation+
                    settings.extraAngle*Math.Min(level-1,6));
                Plan(Size*(.29+.035*Math.Sin(3*angle)));
                if (!Next.SetEquals(Red)) break;
            }
        }

        public static int StepCell(int cell,int size,float x,float z)
        {
            int col=Math.Clamp(cell%size+(int)Math.Round(x),0,size-1);
            int row=Math.Clamp(cell/size+(int)Math.Round(z),0,size-1);
            return row*size+col;
        }

        public static int CellAt(float x,float z,float pitch,int size)
        {
            int col=(int)Math.Floor(x/pitch+size*.5f);
            int row=(int)Math.Floor(z/pitch+size*.5f);
            return col<0 || col>=size || row<0 || row>=size ? -1 : row*size+col;
        }

        public bool CanTarget(int cell) => cell>=0 && cell<Count;
    }
}
