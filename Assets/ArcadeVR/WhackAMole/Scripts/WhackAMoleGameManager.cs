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
        [Header("Audio")]
        [Tooltip("Assign an MP3 or WAV from WhackAMole/Audio. Empty uses the built-in arcade loop.")]
        public AudioClip backgroundMusic;
        [Range(0,1)] public float musicVolume=.35f;
        [Range(0,1)] public float effectsVolume=.8f;
        [Range(0,1)] public float uiVolume=.6f;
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
            audioFx=new Synth(this);
            panel.Draw(0,true);
        }
        public void Play()
        {
            Round.Begin();
            reset=true;
            audioFx.Begin();
        }
        public void Confirm()=>audioFx.Confirm();
        public void TogglePause()
        {
            var previous=Round.Mode;
            Round.Toggle();
            if(previous==Round.Mode) return;
            Confirm();
            audioFx.Pause(Round.Mode==ScreenMode.Paused);
        }
        public void Return()
        {
            audioFx.Stop();
            if(Round.Mode!=ScreenMode.Help && Application.CanStreamedLevelBeLoaded("ArcadeHub"))
            {
                if(!IsInvoking(nameof(LoadHub))) Invoke(nameof(LoadHub),.09f);
                return;
            }
            Round.Begin(true);
            reset=true;
        }
        void LoadHub()=>SceneManager.LoadScene("ArcadeHub");
        void Update()
        {
            controls.Poll();
            var before=Round.Mode;
            float dt=before==ScreenMode.Paused ? 0 : Time.deltaTime;
            Round.Tick(dt);
            if(before==ScreenMode.Complete && Round.Mode==ScreenMode.Playing) audioFx.Play(Cue.NextLevel);
            if(before!=Round.Mode && Round.Mode==ScreenMode.Victory)
            {
                audioFx.Stop();
                audioFx.Play(Cue.Victory);
            }
            for(int i=0;i<9;i++) Room.holes[i].Show(Round.slots[i],Round.Current.seconds,dt,reset);
            controls.Aim(dt,reset);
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
            audioFx.Play(red ? Cue.Error : kind==Kind.Gold ? Cue.Reward : Cue.Bonk);
            if(kind==Kind.Gold) audioFx.Play(Cue.Sparkle);
            if(red && !safe) audioFx.Play(Cue.LifeLost);
            if(Round.Mode==ScreenMode.GameOver)
            {
                audioFx.Stop();
                audioFx.Play(Cue.GameOver);
            }
            if(Round.Mode==ScreenMode.Complete) audioFx.Play(Cue.Complete);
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
