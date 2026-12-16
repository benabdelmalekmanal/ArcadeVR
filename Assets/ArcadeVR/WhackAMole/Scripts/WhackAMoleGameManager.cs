using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;
using static ArcadeVR.WhackAMole.ArcadeRoom;

namespace ArcadeVR.WhackAMole
{
    public sealed class WhackAMoleGameManager : MonoBehaviour
    {
        public const string SceneName="WhackAMole", Record="ArcadeVR.WhackAMole.Best";
        public static void Launch()=>SceneManager.LoadScene(SceneName);
        public GameObject setup,simulator,left,right;
        public Shader glove,toon;
        [Range(.45f,.85f)] public float drop=.68f;
        public Stage[] stages;
        public MoleRound Round {get;private set;}
        public int Best {get;private set;}
        public ArcadeRoom Room {get;private set;}
        MolePanel panel;
        MoleInput controls;
        Synth audioFx;
        bool reset;

        void Awake()
        {
            Round=new MoleRound(stages);
            Best=PlayerPrefs.GetInt(Record);
            var xr=Instantiate(setup);
            var rig=xr.GetComponentInChildren<XROrigin>();
            var hands=new GameObject("Gloves");
            hands.SetActive(false);
            var gloves=hands.AddComponent<MoleGloves>();
            gloves.leftPrefab=left;
            gloves.rightPrefab=right;
            gloves.gloveShader=glove;
            gloves.rig=rig;
            hands.SetActive(true);
            Room=new ArcadeRoom(transform,toon);
            panel=new MolePanel(this,rig.Camera,Room);
            controls=new MoleInput(this,rig,gloves);
            audioFx=new Synth(gameObject);
            panel.Draw(0,true);
        }
        public void Play()
        {
            Round.Begin();
            reset=true;
            audioFx.Play(3);
        }
        public void Return()
        {
            if(Round.Mode!=ScreenMode.Help && Application.CanStreamedLevelBeLoaded("ArcadeHub"))
            {
                SceneManager.LoadScene("ArcadeHub");
                return;
            }
            Round.Begin(true);
            reset=true;
        }
        void Update()
        {
            controls.Poll();
            var before=Round.Mode;
            float dt=before==ScreenMode.Paused ? 0 : Time.deltaTime;
            Round.Tick(dt);
            if(before!=Round.Mode && Round.Mode==ScreenMode.Victory) audioFx.Play(4);
            for(int i=0;i<9;i++) Room.holes[i].Show(Round.slots[i],Round.Current.seconds,dt,reset);
            controls.Aim(dt,reset);
            audioFx.Pause(Round.Mode==ScreenMode.Paused);
            panel.Draw(dt,reset);
            reset=false;
        }
        public bool Strike(int i)
        {
            var kind=Round.slots[i].kind;
            bool safe=Round.Shield>0;
            if(!Round.Hit(i)) return false;
            Room.holes[i].sensor.enabled=false;
            if(kind==Kind.Gold) Room.holes[i].Flash();
            bool red=kind==Kind.Red;
            panel.Flash(i,red ? safe?"SAFE":"-1" : kind==Kind.Gold?"+5":"+1",red?safe?Mint:Pink:kind==Kind.Gold?Gold:White);
            audioFx.Play((int)kind);
            if(Round.Mode==ScreenMode.GameOver) audioFx.Play(5);
            if(Round.Mode==ScreenMode.Complete) audioFx.Play(3);
            if(Round.Total>Best)
            {
                Best=Round.Total;
                PlayerPrefs.SetInt(Record,Best);
            }
            if(Round.Mode!=ScreenMode.Playing) PlayerPrefs.Save();
            return true;
        }
        void OnApplicationPause(bool paused){ if(paused) PlayerPrefs.Save(); }
        void OnDestroy()
        {
            controls?.Dispose();
            Room?.Dispose();
            audioFx?.Dispose();
            PlayerPrefs.Save();
        }
    }
}
