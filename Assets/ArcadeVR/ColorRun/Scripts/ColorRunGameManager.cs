using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;

namespace ArcadeVR.ColorRun
{
    public class ColorRunGameManager : MonoBehaviour
    {
        public const string ScenePath = "Assets/ArcadeVR/ColorRun/Scenes/ColorRun.unity";
        public XROrigin rig;
        public Material neon;
#if UNITY_EDITOR
        public GameObject simulatorPrefab;
#endif
        public TileGridManager grid = new TileGridManager();
        public DifficultyManager difficulty = new DifficultyManager();
        public LifeManager life = new LifeManager();
        public PlayerTileDetector player = new PlayerTileDetector();
        public ColorRunUIManager ui = new ColorRunUIManager();
        [Range(0,1)] public float volume = .6f;
        [Range(1,10)] public int countdown = 3;
        [Range(.1f,.5f)] public float transition = .18f;
        DynamicColorController board;
        ColorRunScoreManager score;
        AudioSource sound;
        AudioClip damage;
        float elapsed, remaining, graceUntil;
        int graceCell = -1;
        bool running, leaving, ready, busy, paused;
        ArcadeGloves gloves;
        int Level => score.Level.CurrentLevel;

        public void Build()
        {
            var arena = new GameObject("Color Run | Eclipse arena").transform;
            arena.SetParent(transform,false);
            grid.Build(arena,neon);
            ui.Build(arena,rig.Camera,grid.Wall);
            ui.BuildPause(rig.Camera);
        }

        IEnumerator Start()
        {
            if (!ui.menu || !ui.HasHearts || grid.surfaces == null || grid.surfaces.Length != grid.Size*grid.Size ||
                !grid.surfaces[0] || !Mathf.Approximately(grid.surfaces[0].transform.localScale.x,grid.pitch-.035f))
            {
                // Serialized menu links may be missing even though the baked arena still exists.
                var oldArena = transform.Find("Color Run | Eclipse arena") ?? transform.Find("Generated arena");
                if (oldArena)
                {
                    oldArena.gameObject.SetActive(false);
                    Destroy(oldArena.gameObject);
                }
                Build();
            }
            sound = gameObject.AddComponent<AudioSource>();
            sound.clip = ColorRunAudioManager.LevelComplete();
            damage = ColorRunAudioManager.LifeLost();
            ui.Bind(this,rig.Camera);
            yield return null;
            player.Init(rig,grid,neon);
            gloves=GetComponent<ArcadeGloves>();
            gloves.SetDesktop(player.Desktop);
            player.ShowingMenu(true);
            score = new ColorRunScoreManager(life,difficulty);
            ResetBoard();
            ui.Present(null);
            ready = true;
        }

        void ResetBoard()
        {
            board = new DynamicColorController(grid.Size,System.Environment.TickCount,Level,difficulty,player.Cell());
            remaining = difficulty.Interval(Level);
            graceCell=-1;
            grid.Paint(board,0,1);
            ui.Display(score,elapsed);
        }

        public void Pause()
        {
            if (!ready || !running || busy || leaving) return;
            running=false;
            paused=true;
            Time.timeScale=0;
            player.ShowingMenu(true);
            ui.SetPaused(score);
        }

        public void Resume()
        {
            if (!paused || busy || leaving) return;
            Time.timeScale=1;
            ui.Hide();
            player.ShowingMenu(false);
            paused=false;
            running=true;
        }

        public void Play()
        {
            if (!ready || running || leaving || busy) return;
            Time.timeScale=1;
            paused=false;
            sound.Stop();
            score.Restart();
            elapsed=0;
            player.Reset();
            ResetBoard();
            StartRunning();
        }

        void StartRunning()
        {
            ui.Hide();
            player.ShowingMenu(false);
            busy = false;
            running = true;
        }

        public void Back()
        {
            if (leaving || busy) return;
            leaving = true;
            Time.timeScale=1;
            StartCoroutine(Return());
        }

        IEnumerator Return()
        {
            yield return null;
            MazeGame.Load(MazeGame.HubPath);
        }

        void LateUpdate()
        {
            // Keep the HUD aligned even during a fade or a step between tiles.
            if (running && !leaving) ui.PositionPause();
        }

        void Update()
        {
            if (!ready || leaving || busy) return;
#if UNITY_EDITOR
            if (UnityEngine.InputSystem.Keyboard.current?.f2Key.wasPressedThisFrame==true)
            {
                player.ToggleSimulator(simulatorPrefab);
                gloves.SetDesktop(player.Desktop);
                player.ShowingMenu(!running);
                if (paused) ui.SetPaused(score);
                else if (!running) ui.Present(null);
                return;
            }
#endif
            if (player.PausePressed())
            {
                if (paused) Resume(); else Pause();
                return;
            }
            if (running) ui.PositionPause();
            if (player.Desktop && UnityEngine.InputSystem.Mouse.current?.leftButton.wasPressedThisFrame==true)
            {
                if (ui.MouseClick()) return;
            }
            if (!running) return;
            int target = player.Move(board);
            int cell = player.Cell();
            elapsed += Time.deltaTime;
            remaining -= Time.deltaTime;
            if (cell!=graceCell || elapsed>=graceUntil) graceCell=-1;
            bool hit = score.Touch(board,cell==graceCell ? -1 : cell,elapsed);
            if (hit) sound.PlayOneShot(damage,volume);
            if (!score.Lost && !score.Completed && board.CanTarget(target))
            {
                StartCoroutine(Travel(target));
                return;
            }
            if (!score.Lost && !score.Completed && remaining<=0)
            {
                bool safe=!board.Red.Contains(cell);
                board.Advance(cell);
                if (safe && board.Red.Contains(cell))
                {
                    graceCell=cell;
                    graceUntil=elapsed+player.arrivalGrace;
                }
                remaining = difficulty.Interval(Level);
                if (score.Touch(board,cell==graceCell ? -1 : cell,elapsed)) sound.PlayOneShot(damage,volume);
            }
            bool end = score.Lost || score.Completed;
            float warningLength=Mathf.Clamp(difficulty.warning,.55f,difficulty.Interval(Level)-.1f);
            grid.Paint(board,.75f*Mathf.SmoothStep(0,1,1-remaining/warningLength),
                end ? 1 : 1-Mathf.Exp(-4*Time.deltaTime/Mathf.Clamp(difficulty.fade,.1f,.5f)));
            ui.Display(score,elapsed);
            if (end) StartCoroutine(EndLevel());
        }

        IEnumerator Travel(int target)
        {
            busy=true;
            yield return Fade(true);
            player.Place(target);
            ui.PositionPause();
            graceCell=-1;
            if (score.Touch(board,target,elapsed)) sound.PlayOneShot(damage,volume);
            grid.Paint(board,0,1);
            ui.Display(score,elapsed);
            yield return Fade(false);
            if (score.Completed || score.Lost) yield return EndLevel();
            else busy=false;
        }

        IEnumerator EndLevel()
        {
            busy=true;
            running=false;
            PlayerPrefs.SetInt("ColorRun.Best",Mathf.Max(score.Total,ColorRunUIManager.Best));
            PlayerPrefs.Save();
            player.ShowingMenu(true);
            if (score.Lost)
            {
                ui.Present(score);
                busy=false;
                yield break;
            }

            sound.PlayOneShot(sound.clip,volume);
            score.Next();
            ResetBoard();
            ui.Present(null);
            for (int seconds=countdown;seconds>0;seconds--)
            {
                ui.Count(Level,seconds);
                yield return new WaitForSeconds(1);
            }
            StartRunning();
        }

        IEnumerator Fade(bool darken)
        {
            for (float t=0;t<transition;t+=Time.deltaTime)
            {
                ui.Fade(Mathf.SmoothStep(0,1,darken ? t/transition : 1-t/transition));
                yield return null;
            }
            ui.Fade(darken ? 1 : 0);
        }

        void OnDestroy()
        {
            if (paused) Time.timeScale=1;
            player.Dispose();
            ui.Dispose();
            if (damage) Destroy(damage);
            if (sound && sound.clip) Destroy(sound.clip);
        }
    }
}
