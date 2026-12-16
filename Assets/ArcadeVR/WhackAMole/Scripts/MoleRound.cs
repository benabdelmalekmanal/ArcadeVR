using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace ArcadeVR.WhackAMole
{
    [Serializable]
    public class Stage
    {
        [Min(1)] public int goal;
        [Min(.2f)] public float seconds;
        [Range(1,9)] public int limit;
        [Range(0,.8f)] public float red;
        [Range(0,.2f)] public float gold = .14f;
        [Min(.02f)] public float interval;
    }

    public enum ScreenMode { Menu, Help, Playing, Paused, Complete, GameOver, Victory }
    public enum Kind { Normal, Gold, Red }
    public class Slot
    {
        public Kind kind;
        public float remaining;
        public bool Active => remaining > 0;
    }

    public sealed class MoleRound
    {
        public readonly Slot[] slots = new Slot[9];
        readonly Stage[] stages;
        public ScreenMode Mode { get; private set; }
        public int Index { get; private set; }
        public int Total { get; private set; }
        public int Points { get; private set; }
        public int Lives { get; private set; } = 5;
        public float Shield { get; private set; }
        public float Transition { get; private set; }
        public Stage Current => stages[Index];
        float delay;
        public MoleRound(Stage[] settings)
        {
            stages=settings;
            for(int i=0;i<9;i++) slots[i]=new Slot();
        }
        public void Begin(bool menu=false)
        {
            Index=Points=Total=0;
            delay=Shield=Transition=0;
            Lives=5;
            Clear();
            Mode=menu ? ScreenMode.Menu : ScreenMode.Playing;
        }
        void Clear(){ foreach(var slot in slots) slot.remaining=0; }
        public void Help(){ if(Mode==ScreenMode.Menu) Mode=ScreenMode.Help; }
        public void Toggle()
        {
            if(Mode==ScreenMode.Playing) Mode=ScreenMode.Paused;
            else if(Mode==ScreenMode.Paused) Mode=ScreenMode.Playing;
        }
        public void Tick(float dt)
        {
            if(Mode==ScreenMode.Complete && (Transition-=dt)<=0)
            {
                if(Index==stages.Length-1){ Mode=ScreenMode.Victory; return; }
                Index++;
                Points=0;
                delay=0;
                Mode=ScreenMode.Playing;
            }
            if(Mode!=ScreenMode.Playing) return;
            Shield=Mathf.Max(0,Shield-dt);
            int count=0;
            foreach(var slot in slots)
                if(slot.Active && (slot.remaining-=dt)>0) count++;
            delay-=dt;
            if(count>=Current.limit || count==9 || delay>0) return;
            int choice=Random.Range(0,9-count);
            foreach(var slot in slots)
            {
                if(slot.Active || choice--!=0) continue;
                float roll=Random.value;
                slot.kind=roll<Current.red ? Kind.Red : roll<Current.red+Current.gold ? Kind.Gold : Kind.Normal;
                slot.remaining=Current.seconds;
                delay=Current.interval;
                break;
            }
        }
        public bool Hit(int i)
        {
            Slot slot=slots[i];
            if(Mode!=ScreenMode.Playing || !slot.Active) return false;
            slot.remaining=0;
            if(slot.kind==Kind.Red)
            {
                if(Shield>0) return true;
                Shield=2;
                if(--Lives==0){ Clear(); Mode=ScreenMode.GameOver; }
            }
            else
            {
                int award=slot.kind==Kind.Normal ? 1 : 5;
                Points+=award;
                Total+=award;
                if(Points>=Current.goal)
                {
                    Clear();
                    Transition=1.65f;
                    Mode=ScreenMode.Complete;
                }
            }
            return true;
        }
    }
}
