using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.XR.Interaction.Toolkit.UI;
using static ArcadeVR.WhackAMole.ArcadeRoom;

namespace ArcadeVR.WhackAMole
{
    public sealed class MolePanel
    {
        readonly RectTransform panel;
        readonly Font font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        readonly Text stats,status,help;
        readonly Image progress;
        readonly Image[,] hearts=new Image[5,3];
        readonly Button play,pause,resume,restart,guide,menu;
        readonly Text[] flashes=new Text[9];
        readonly float[] times=new float[9];
        readonly Camera eye;
        readonly ArcadeRoom room;
        readonly WhackAMoleGameManager game;
        int points=-1,total,level,best;
        int lives=-1;
        bool shielded;
        ScreenMode? last;

        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h)
        {
            var rect=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent,false);
            rect.sizeDelta=new Vector2(w,h);
            rect.anchoredPosition=new Vector2(x,y);
            return rect;
        }
        Image Box(float x,float y,float w,float h,string color)
        {
            var image=Rect(panel,"Light",x,y,w,h).gameObject.AddComponent<Image>();
            image.raycastTarget=false;
            image.color=Tint(color);
            return image;
        }
        Text Label(Transform parent,string value,float x,float y,int size,string color,float w=1120,float h=66)
        {
            var t=Rect(parent,value,x,y,w,h).gameObject.AddComponent<Text>();
            t.font=font;
            t.fontStyle=FontStyle.Bold;
            t.fontSize=size;
            t.alignment=TextAnchor.MiddleCenter;
            t.color=Tint(color);
            t.raycastTarget=false;
            t.text=value;
            return t;
        }
        Button Key(string title,float x,float y,string color,UnityAction action)
        {
            var image=Box(x,y,316,65,color);
            image.name=title;
            image.raycastTarget=true;
            var b=image.gameObject.AddComponent<Button>();
            b.targetGraphic=image;
            var palette=b.colors;
            palette.highlightedColor=new Color(.66f,.78f,1);
            b.colors=palette;
            if(title!="PAUSE" && title!="RESUME") b.onClick.AddListener(game.Confirm);
            b.onClick.AddListener(action);
            Label(image.transform,title,0,0,28,Ink,315);
            return b;
        }
        public MolePanel(WhackAMoleGameManager owner,Camera camera,ArcadeRoom arena)
        {
            game=owner;
            eye=camera;
            room=arena;
            panel=Rect(room.root,"Scoreboard",0,0,1200,524);
            panel.localPosition=new Vector3(0,.69f,2.22f);
            panel.localScale=Vector3.one*.00158f;
            var canvas=panel.gameObject.AddComponent<Canvas>();
            canvas.renderMode=RenderMode.WorldSpace;
            canvas.worldCamera=eye;
            panel.gameObject.AddComponent<GraphicRaycaster>();
            panel.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            Box(0,0,1200,524,Plum);
            Box(0,0,1184,508,Ink);
            Box(0,250,1184,7,Mint);
            Box(0,-250,1184,7,Pink);
            Label(panel,"WHACK-A-MOLE VR",0,196,58,Mint);
            stats=Label(panel,"Stats",0,119,32,White);
            Box(0,70,1000,13,Plum);
            progress=Box(-500,70,1000,13,Gold);
            progress.rectTransform.pivot=new Vector2(0,.5f);
            for(int i=0;i<5;i++)
            {
                int x=(i-2)*58;
                hearts[i,0]=Box(x,18,26,26,Pink);
                hearts[i,0].transform.localRotation=Quaternion.Euler(0,0,45);
                for(int j=1;j<3;j++)
                {
                    hearts[i,j]=Box(x+(j==1?-10:10),28,18,18,Pink);
                    hearts[i,j].transform.localRotation=Quaternion.Euler(0,0,45);
                }
            }
            status=Label(panel,"",0,-49,42,Gold);
            help=Label(panel,"",0,-150,30,White,1130,116);
            play=Key("PLAY",-340,-164,Mint,game.Play);
            guide=Key("HOW TO PLAY",0,-164,Gold,game.Round.Help);
            pause=Key("PAUSE",0,-164,White,game.TogglePause);
            resume=Key("RESUME",-340,-164,Mint,game.TogglePause);
            restart=Key("RESTART",0,-164,Gold,game.Play);
            menu=Key("RETURN TO MENU",340,-164,Pink,game.Return);
            for(int i=0;i<9;i++)
            {
                var fx=Rect(room.holes[i].anchor,"Pop",0,0,260,90);
                fx.localScale=Vector3.one*.00125f;
                fx.gameObject.AddComponent<Canvas>().renderMode=RenderMode.WorldSpace;
                flashes[i]=Label(fx,"",0,0,68,White,260,90);
                fx.gameObject.SetActive(false);
            }
        }
        public void Flash(int i,string value,string color)
        {
            flashes[i].text=value;
            flashes[i].color=Tint(color);
            times[i]=.48f;
        }
        public void Draw(float dt,bool reset)
        {
            var r=game.Round;
            var mode=r.Mode;
            if(points!=r.Points || level!=r.Index || total!=r.Total || best!=game.Best)
            {
                points=r.Points; total=r.Total; level=r.Index; best=game.Best;
                stats.text=$"LV  {level+1:00}      SCORE  {points} / {r.Current.goal}      TOTAL  {total}      BEST  {best}";
                progress.rectTransform.sizeDelta=new Vector2(1000*Mathf.Clamp01((float)points/r.Current.goal),13);
            }
            if(lives!=r.Lives || shielded!=(r.Shield>0))
            {
                lives=r.Lives;
                shielded=r.Shield>0;
                for(int i=0;i<5;i++)
                {
                    Color color=Tint(i>=lives?Plum:shielded?Mint:Pink);
                    for(int j=0;j<3;j++) hearts[i,j].color=color;
                }
            }
            for(int i=0;i<9;i++)
            {
                var fx=flashes[i].transform.parent;
                if(reset) times[i]=0;
                fx.gameObject.SetActive(times[i]>0);
                if(times[i]<=0) continue;
                fx.localPosition=new Vector3(0,.22f+(.48f-times[i])*.46f,0);
                fx.rotation=eye.transform.rotation;
                times[i]-=dt;
            }
            status.transform.localScale=Vector3.one*(mode==ScreenMode.Complete ? 1+.1f*Mathf.Sin(12*r.Transition) : 1);
            if(last==mode) return;
            last=mode;
            bool home=mode==ScreenMode.Menu, paused=mode==ScreenMode.Paused;
            bool end=mode==ScreenMode.GameOver || mode==ScreenMode.Victory;
            play.gameObject.SetActive(home);
            guide.gameObject.SetActive(home);
            pause.gameObject.SetActive(mode==ScreenMode.Playing);
            resume.gameObject.SetActive(paused);
            restart.gameObject.SetActive(paused||end);
            menu.gameObject.SetActive(home||paused||end||mode==ScreenMode.Help);
            menu.transform.localPosition=new Vector3(mode==ScreenMode.Help?0:340,mode==ScreenMode.Help?-180:-164,0);
            help.text=mode==ScreenMode.Help ? "Aim + click or right trigger    /    ESC or B to pause" : "";
            help.transform.localPosition=new Vector3(0,-99,0);
            status.text=mode switch
            {
                ScreenMode.Playing => "BROWN  +1      GOLD  +5      RED  -1 LIFE",
                ScreenMode.Help => "BROWN  +1      GOLD  +5      RED  -1 LIFE",
                ScreenMode.Paused => "PAUSED",
                ScreenMode.Complete => "LEVEL COMPLETE",
                ScreenMode.GameOver => "GAME OVER    /    "+total,
                ScreenMode.Victory => "VICTORY    /    "+total,
                _ => "TEN LEVELS    /    FIVE LIVES"
            };
        }
    }
}
