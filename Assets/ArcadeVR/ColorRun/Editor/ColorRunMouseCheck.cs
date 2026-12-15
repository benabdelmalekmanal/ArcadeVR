using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace ArcadeVR.ColorRun
{
    public static class ColorRunMouseCheck
    {
        const string Key="ArcadeVR.MouseTest";
        static Mouse mouse;
        static ColorRunGameManager game;

        [InitializeOnLoadMethod]
        static void Register()
        {
            EditorApplication.playModeStateChanged -= Mode;
            EditorApplication.playModeStateChanged += Mode;
        }

        [MenuItem("Tools/ArcadeVR/Test Color Run Mouse")]
        static void Run()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            {
                Debug.LogWarning("[MouseCheck] Editor busy");
                return;
            }
            SessionState.SetString(Key+"previous",AssetDatabase.GetAssetPath(EditorSceneManager.playModeStartScene));
            SessionState.SetBool(Key,true);
            EditorSceneManager.playModeStartScene=AssetDatabase.LoadAssetAtPath<SceneAsset>(ColorRunGameManager.ScenePath);
            Debug.Log("[MouseCheck] Entering Play Mode");
            EditorApplication.EnterPlaymode();
        }

        static void Mode(PlayModeStateChange mode)
        {
            if (!SessionState.GetBool(Key,false)) return;
            if (mode==PlayModeStateChange.EnteredPlayMode)
            {
                game=UnityEngine.Object.FindObjectOfType<ColorRunGameManager>();
                if (!game) { Debug.LogError("[MouseCheck] Missing manager"); EditorApplication.ExitPlaymode(); return; }
                game.StartCoroutine(Check());
            }
            if (mode==PlayModeStateChange.EnteredEditMode)
            {
                var path=SessionState.GetString(Key+"previous","");
                EditorSceneManager.playModeStartScene=path=="" ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
                SessionState.SetBool(Key,false);
            }
        }

        static T Field<T>(string name) => (T)typeof(ColorRunGameManager).GetField(name,
            BindingFlags.Instance|BindingFlags.NonPublic).GetValue(game);
        static void Require(bool ok,string message)
        {
            if (!ok) throw new InvalidOperationException(message);
            Debug.Log("[MouseCheck] PASS "+message);
        }

        static MouseState? pending;
        static void UseTestMouse()
        {
            if (InputState.currentUpdateType!=InputUpdateType.Dynamic || !pending.HasValue) return;
            // Hold the test pointer between clicks, even when a physical mouse is attached.
            InputState.Change(mouse,pending.Value);
            mouse.MakeCurrent();
        }

        static IEnumerator Check()
        {
            bool saved=PlayerPrefs.HasKey("ColorRun.Best");
            int previous=PlayerPrefs.GetInt("ColorRun.Best");
            var steps=Steps();
            while (true)
            {
                try { if (!steps.MoveNext()) break; }
                catch (Exception e) { Debug.LogError("[MouseCheck] FAIL "+e); break; }
                yield return steps.Current;
            }
            InputSystem.onAfterUpdate-=UseTestMouse;
            if (mouse!=null && mouse.added) InputSystem.RemoveDevice(mouse);
            if (saved) PlayerPrefs.SetInt("ColorRun.Best",previous);
            else PlayerPrefs.DeleteKey("ColorRun.Best");
            PlayerPrefs.Save();
            EditorApplication.ExitPlaymode();
        }

        static IEnumerator Steps()
        {
            pending=null;
            foreach (var window in Resources.FindObjectsOfTypeAll<EditorWindow>())
                if (window.GetType().Name=="GameView") { window.Focus(); break; }
            for (int i=0;i<10;i++) yield return null;
            Require(game.player.Desktop && Field<bool>("ready"),"desktop ready");
            mouse=InputSystem.AddDevice<Mouse>();
            InputSystem.onAfterUpdate+=UseTestMouse;
            var cam=game.rig.Camera;
            Vector2 ButtonPoint(string name)
            {
                foreach (var b in UnityEngine.Object.FindObjectsOfType<Button>())
                    if (b.name==name) return cam.WorldToScreenPoint(b.transform.position);
                throw new Exception("No active button "+name);
            }
            void Send(Vector2 pos,bool down)
            {
                pending=new MouseState {position=pos}.WithButton(MouseButton.Left,down);
            }
            var pos=ButtonPoint("PLAY");
            Send(pos,true);
            yield return null;
            Send(pos,false);
            yield return null;
            int start=game.player.Cell();
            Require(Field<bool>("running") && !Field<bool>("busy") && start==40,"PLAY consumed");
            var board=Field<DynamicColorController>("board");
            var score=Field<ColorRunScoreManager>("score");
            foreach (string label in new[]{"PAUSE","RESUME"})
            {
                pos=ButtonPoint(label);
                Send(pos,true);
                yield return null;
                Send(pos,false);
                yield return null;
                Require(Field<bool>("paused")==(label=="PAUSE") && !Field<bool>("busy") &&
                    game.player.Cell()==start,label+" consumed");
            }
            Require(board.Green.Contains(start) && board.Next.Contains(start),"green spawn before red wave");
            float deadline=Time.realtimeSinceStartup+18;
            while (!board.Red.Contains(start) && Time.realtimeSinceStartup<deadline)
            {
                if (score.Life.Lives!=5) throw new Exception("Damage on green");
                yield return null;
            }
            Require(board.Red.Contains(start) && score.Life.Lives==5 && Field<int>("graceCell")==start,
                "green safe and grace period active");
            while (score.Life.Lives==5 && Time.realtimeSinceStartup<deadline) yield return null;
            Require(score.Life.Lives==4 && game.player.Cell()==start,"stationary damage, no relocation");
            while (score.Life.Protected(Field<float>("elapsed")) && Time.realtimeSinceStartup<deadline) yield return null;
            Require(score.Life.Lives==4 && game.player.Cell()==start,"continuous red contact costs one life");
            int points=0, lives=4;
            foreach (string color in new[]{"red","green","black","blue","blue","blue","blue","blue",
                "blue","blue","blue","blue","blue"})
            {
                var cells=color=="green" ? board.Green : color=="blue" ? board.Blue :
                    color=="red" ? board.Red : board.Black;
                int target;
                deadline=Time.realtimeSinceStartup+8;
                do
                {
                    target=-1;
                    float far=0;
                    foreach (int cell in cells)
                    {
                        float d=Vector3.Distance(cam.transform.position,game.grid.surfaces[cell].transform.position);
                        if (d>far && cell!=game.player.Cell()) { far=d; target=cell; }
                    }
                    if (target<0 || Time.realtimeSinceStartup>=deadline)
                        throw new Exception("No stable target for "+color);
                    var center=game.grid.surfaces[target].transform.position+Vector3.up*.035f;
                    cam.transform.LookAt(center);
                    pos=cam.WorldToScreenPoint(center);
                    Send(pos,false);
                    yield return null;
                    // The wave can change during the hover frame, before mouse-down.
                    if (!cells.Contains(target)) Debug.Log("[MouseCheck] Wave changed before click, aiming again");
                } while (!cells.Contains(target));
                var cursor=GameObject.Find("Tile cursor");
                Require(cursor!=null,color+" hover cursor");
                var hit=cursor.transform.position;
                int aimed=DynamicColorController.CellAt(hit.x,hit.z,game.grid.pitch,game.grid.Size);
                Require(aimed==target,"cursor on target");
                Send(pos,true);
                yield return null;
                Send(pos,false);
                yield return null;
                deadline=Time.realtimeSinceStartup+12;
                while (Field<bool>("busy") && Time.realtimeSinceStartup<deadline) yield return null;
                if (color=="red") lives--;
                if (color=="blue") points++;
                Require(game.player.Cell()==target && !Field<bool>("busy"),$"{color} movement, no relocation: expected {target}, actual {game.player.Cell()}");
                Require(score.Total==points && score.Life.Lives==lives,
                    $"{color} total {score.Total}/{points} lives {score.Life.Lives}/{lives}");
                Require(Field<DynamicColorController>("board").Blue.Count==5,"five blue tiles");
            }
            Require(score.Level.CurrentLevel==2 && score.Level.TargetScore==15 && score.Points==0 &&
                score.Total==10 && score.Life.Lives==3 && Field<bool>("running"),"automatic level 2");
            Debug.Log("[MouseCheck] ALL PASSED");
        }
    }
}
