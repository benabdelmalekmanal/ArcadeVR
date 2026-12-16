using System;
using System.Linq;
using System.Collections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Object=UnityEngine.Object;

namespace ArcadeVR.WhackAMole
{
    public static class WhackPlayCheck
    {
        const string Key="Whack.PlayCheck";
        static Mouse mouse;
        static Keyboard keyboard;
        static KeyboardState keys;
        static MouseState state;
        static WhackAMoleGameManager game;
        static Camera cam;
        static void Capture(string name)
        {
            if(!Application.isBatchMode || SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null) return;
            var target=RenderTexture.GetTemporary(1280,720,24);
            var previous=RenderTexture.active;
            var output=new Texture2D(1280,720,TextureFormat.RGB24,false);
            try
            {
                cam.targetTexture=target;
                cam.Render();
                RenderTexture.active=target;
                output.ReadPixels(new Rect(0,0,1280,720),0,0);
                output.Apply();
                System.IO.File.WriteAllBytes(name+".png",output.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture=null;
                RenderTexture.active=previous;
                RenderTexture.ReleaseTemporary(target);
                Object.Destroy(output);
            }
        }
        static void Require(bool ok,string name)
        {
            if(!ok) throw new Exception(name);
            Debug.Log("[Whack] PASS "+name);
        }
        [MenuItem("Tools/ArcadeVR/Test Whack-a-Mole PC")]
        public static void Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode) return;
            SessionState.SetString(Key+"scene",AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            SessionState.SetBool(Key,true);
            EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(
                "Assets/ArcadeVR/WhackAMole/Scenes/WhackAMole.unity");
            EditorApplication.EnterPlaymode();
        }
        [InitializeOnLoadMethod]
        static void Register()
        {
            EditorApplication.playModeStateChanged-=Mode;
            EditorApplication.playModeStateChanged+=Mode;
        }
        static void Mode(PlayModeStateChange mode)
        {
            if(!SessionState.GetBool(Key,false)) return;
            if(mode==PlayModeStateChange.EnteredPlayMode)
            {
                game=Object.FindObjectOfType<WhackAMoleGameManager>();
                if(game) game.StartCoroutine(Check());
                else { Debug.LogError("[Whack] Missing game"); EditorApplication.ExitPlaymode(); }
            }
            if(mode!=PlayModeStateChange.EnteredEditMode) return;
            SessionState.SetBool(Key,false);
            string previous=SessionState.GetString(Key+"scene","");
            EditorSceneManager.playModeStartScene=previous==""?null:AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
            if(Application.isBatchMode) EditorApplication.Exit(SessionState.GetBool(Key+"pass",false)?0:1);
        }
        static void Move()
        {
            if(InputState.currentUpdateType!=InputUpdateType.Dynamic) return;
            InputState.Change(mouse,state);
            mouse.MakeCurrent();
            if(keyboard!=null)
            {
                InputState.Change(keyboard,keys);
                keyboard.MakeCurrent();
            }
        }
        static IEnumerator Check()
        {
            SessionState.SetBool(Key+"pass",false);
            const string record=WhackAMoleGameManager.Record;
            bool saved=PlayerPrefs.HasKey(record);
            int best=PlayerPrefs.GetInt(record);
            var steps=Steps();
            while(true)
            {
                try { if(!steps.MoveNext()) break; }
                catch(Exception e){ Debug.LogError("[Whack] FAIL "+e); break; }
                yield return steps.Current;
            }
            InputSystem.onAfterUpdate-=Move;
            if(!Application.isBatchMode && mouse!=null && mouse.added) InputSystem.RemoveDevice(mouse);
            if(saved) PlayerPrefs.SetInt(record,best); else PlayerPrefs.DeleteKey(record);
            PlayerPrefs.Save();
            if(Application.isBatchMode && SessionState.GetBool(Key+"pass",false) &&
                Application.CanStreamedLevelBeLoaded("ArcadeHub"))
            {
                SessionState.SetBool(Key+"pass",false);
                double deadline=EditorApplication.timeSinceStartup+25;
                int frames=0;
                void CheckHub()
                {
                    bool loaded=UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="ArcadeHub";
                    if((!loaded || ++frames<15) && EditorApplication.timeSinceStartup<deadline) return;
                    EditorApplication.update-=CheckHub;
                    SessionState.SetBool(Key+"pass",loaded);
                    Debug.Log(loaded?"[Whack] PASS ArcadeHub return":"[Whack] FAIL ArcadeHub return");
                    EditorApplication.ExitPlaymode();
                }
                EditorApplication.update+=CheckHub;
                Object.FindObjectsOfType<Button>().Single(b=>b.name=="RETURN TO MENU").onClick.Invoke();
                yield break;
            }
            EditorApplication.ExitPlaymode();
        }
        static IEnumerator Steps()
        {
            yield return null;
            yield return null;
            cam=Camera.main;
            var r=game.Round;
            foreach(var window in Resources.FindObjectsOfTypeAll<EditorWindow>())
                if(window.GetType().Name=="GameView") { window.Focus(); break; }
            for(int i=0;i<8;i++) yield return null;
            mouse=InputSystem.AddDevice<Mouse>();
            if(Application.isBatchMode) keyboard=InputSystem.AddDevice<Keyboard>();
            InputSystem.onAfterUpdate+=Move;
            Require(cam && game.simulator && game.Room.holes.Length==9 && r.slots.All(s=>!s.Active),"scene, simulator and menu");
            Capture("WhackMenu");
            AudioSource Source(string name)=>game.transform.Find(name).GetComponent<AudioSource>();
            var music=Source("Background Music");
            var fx=Source("Sound Effects");
            var ui=Source("UI Sounds");
            Require(!music.isPlaying && music.loop && music.clip && music!=fx && fx!=ui && ui!=music,
                "independent audio channels, music silent at menu");
            Require(music.volume==game.musicVolume && fx.volume==game.effectsVolume &&
                ui.volume==game.uiVolume,"channel volumes");
            var gloves=Object.FindObjectsOfType<Animator>().Where(a=>a.name.EndsWith("glove")).ToArray();
            Require(gloves.Length==2 && gloves.All(a=>a.isInitialized &&
                a.GetLayerIndex("Point Layer")>=0 && a.GetLayerIndex("Thumb Layer")>=0),"both glove animators initialized");
            var controller=Object.FindObjectsOfType<ActionBasedController>(true).First(c=>c.name=="Right Controller");
            var ray=controller.GetComponentsInChildren<XRRayInteractor>(true).First(x=>x.name=="Ray Interactor");
            Require(ray.enableUIInteraction && controller.uiPressAction.action.enabled &&
                EventSystem.current.currentInputModule is XRUIInputModule && Object.FindObjectOfType<TrackedDeviceGraphicRaycaster>(),"XR UI and trigger");
            foreach(string title in new[]{"HOW TO PLAY","RETURN TO MENU","PLAY","PAUSE","RESUME"})
            {
                var button=Object.FindObjectsOfType<Button>().Single(b=>b.name==title);
                var pos=cam.WorldToScreenPoint(button.transform.position);
                state=new MouseState{position=pos};
                yield return null;
                state=state.WithButton(MouseButton.Left);
                yield return null;
                state=state.WithButton(MouseButton.Left,false);
                yield return null;
                yield return null;
                var expected=title switch{
                    "HOW TO PLAY"=>ScreenMode.Help, "RETURN TO MENU"=>ScreenMode.Menu,
                    "PAUSE"=>ScreenMode.Paused, _=>ScreenMode.Playing };
                Require(r.Mode==expected,title+" at "+pos+" mode "+r.Mode);
                if(title=="PLAY" || title=="RESUME") Require(music.isPlaying,title+" music");
                if(title=="PAUSE")
                {
                    int pausedAt=music.timeSamples;
                    yield return null;
                    yield return null;
                    Require(!music.isPlaying && music.timeSamples==pausedAt,"music position frozen");
                    var active=r.slots.First(s=>s.Active);
                    float remaining=active.remaining;
                    r.Tick(5);
                    Require(active.remaining==remaining && !game.Strike(Array.IndexOf(r.slots,active)),"freeze");
                }
            }
            int index=Array.FindIndex(r.slots,s=>s.Active);
            r.slots[index].kind=Kind.Gold;
            state=new MouseState{position=cam.WorldToScreenPoint(game.Room.holes[index].sensor.bounds.center)};
            yield return null;
            Require(r.Total==0 && r.slots[index].Active,"hover alone has no effect");
            int other=(index+1)%9;
            r.slots[other].kind=Kind.Normal;
            r.slots[other].remaining=2;
            state=state.WithButton(MouseButton.Left);
            yield return null;
            state=state.WithButton(MouseButton.Left,false);
            Require(r.Total==5 && !game.Strike(index),"mouse bonus and single hit");
            Require(music.isPlaying && fx.isPlaying,"music and reward playing together");
            state=new MouseState{position=cam.WorldToScreenPoint(game.Room.holes[other].sensor.bounds.center)};
            yield return null;
            state=state.WithButton(MouseButton.Left);
            yield return null;
            state=state.WithButton(MouseButton.Left,false);
            Require(r.Total==6 && !game.Strike(other),"second press on another mole during swing");
            for(int i=0;i<9;i++)
            {
                var hole=game.Room.holes[i];
                Vector3 center=hole.anchor.TransformPoint(hole.sensor.center);
                Vector3 screen=cam.WorldToViewportPoint(center);
                Require(screen.z>0 && screen.x>0 && screen.x<1 && screen.y>0 && screen.y<1,
                    "visible hole "+i);
            }
            for(int i=0;i<3;i++)
            {
                r.slots[3+i].remaining=2.6f;
                r.slots[3+i].kind=(Kind)i;
            }
            yield return null;
            Capture("WhackArena");
            foreach(var slot in r.slots) slot.remaining=0;
            void Force(Kind kind)
            {
                r.slots[0].remaining=1;
                r.slots[0].kind=kind;
                if(!game.Strike(0)) throw new Exception("hit "+kind);
            }
            Force(Kind.Red);
            r.Tick(1.99f);
            Force(Kind.Red);
            Require(r.Lives==4 && r.Total==6,"life protection and points");
            for(int i=0;i<4;i++){r.Tick(2); Force(Kind.Red);}
            yield return null;
            Require(r.Mode==ScreenMode.GameOver && r.Lives==0,"game over");
            Require(!music.isPlaying,"music stopped on game over");
            var restart=Object.FindObjectsOfType<Button>().Single(b=>b.name=="RESTART");
            restart.onClick.Invoke();
            Require(music.isPlaying && music.timeSamples<1024 && game.GetComponentsInChildren<AudioSource>().Length==3,
                "restart resets one music track");
            Require(r.Lives==5 && r.Total==0 && r.Index==0,"restart");
            if(Application.isBatchMode)
            {
                foreach(var mode in new[]{ScreenMode.Paused,ScreenMode.Playing})
                {
                    keys=new KeyboardState(UnityEngine.InputSystem.Key.Escape);
                    yield return null;
                    keys=default;
                    yield return null;
                    Require(r.Mode==mode,"Escape "+mode);
                }
            }
            for(int i=0;i<10;i++)
            {
                for(int t=0;t<300;t++)
                {
                    r.Tick(.05f);
                    if(r.slots.Count(s=>s.Active)>r.Current.limit) throw new Exception("spawn limit");
                }
                Require(r.Lives==5 && r.Points==0 && r.Index==i,"miss and limit "+i);
                int goal=r.Current.goal;
                for(int j=0;j<goal;j+=5) Force(Kind.Gold);
                Require(r.Mode==ScreenMode.Complete,"level "+(i+1));
                if(i<9)
                {
                    int sample=music.timeSamples;
                    r.Tick(1.64f);
                    for(int j=0;j<60 && r.Mode==ScreenMode.Complete;j++) yield return null;
                    Require(music.isPlaying && music.timeSamples>=sample-1024,"continuous music level "+(i+2));
                }
                else while(r.Mode==ScreenMode.Complete) yield return null;
            }
            yield return null;
            Require(r.Mode==ScreenMode.Victory && r.Total==875 && PlayerPrefs.GetInt(WhackAMoleGameManager.Record)>=875,"victory and record");
            Require(!music.isPlaying,"music stopped on victory");
            if(Application.isBatchMode)
            {
                foreach(bool active in new[]{true,false})
                {
                    keys=new KeyboardState(UnityEngine.InputSystem.Key.F6);
                    yield return null;
                    keys=default;
                    for(int i=0;i<5;i++) yield return null;
                    var simulator=Object.FindObjectOfType<UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation.XRDeviceSimulator>();
                    Require((simulator!=null)==active,"F6 simulator "+active);
                }
            }
            Debug.Log("[Whack] ALL PASSED");
            SessionState.SetBool(Key+"pass",true);
        }
    }
}
