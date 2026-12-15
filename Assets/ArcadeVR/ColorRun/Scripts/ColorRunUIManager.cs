using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.InputSystem;

namespace ArcadeVR.ColorRun
{
    [System.Serializable]
    public class ColorRunUIManager
    {
        [HideInInspector] public RectTransform menu;
        [SerializeField, HideInInspector] Text title, detail, score;
        [SerializeField, HideInInspector] Button play, help, best, back;
        [SerializeField, HideInInspector] Image progress;
        Camera camera;
        [Range(.8f,2)] public float pauseDistance=1.6f;
        [SerializeField,HideInInspector] Button pause, resume, restart;
        RectTransform pausePanel;
        float wallLimit;
        public void BuildPause(Camera view)
        {
            if (pause && resume && restart && resume.transform.parent==menu &&
                restart.transform.parent==menu && pause.transform.parent.parent==menu.parent) return;
            Button Copy(string name,Transform parent,float y)
            {
                var button=Object.Instantiate(play,parent,false);
                button.name=name;
                button.GetComponentInChildren<Text>(true).name=name;
                button.GetComponentInChildren<Text>(true).text=name;
                ((RectTransform)button.transform).anchoredPosition=Vector2.up*y;
                button.gameObject.SetActive(false);
                return button;
            }
            resume=Copy("RESUME",menu,32);
            restart=Copy("RESTART",menu,-53);
            var panel=new GameObject("Pause HUD",typeof(RectTransform),typeof(Canvas),typeof(TrackedDeviceGraphicRaycaster));
            var canvas=panel.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.WorldSpace;
            canvas.worldCamera=view;
            pausePanel=(RectTransform)panel.transform;
            pausePanel.SetParent(menu.parent,false);
            pausePanel.sizeDelta=new Vector2(210,68);
            pause=Copy("PAUSE",pausePanel,0);
            ((RectTransform)pause.transform).sizeDelta=pausePanel.sizeDelta;
            pause.GetComponentInChildren<Text>(true).rectTransform.sizeDelta=pausePanel.sizeDelta;
        }

        public void PositionPause()
        {
            if (!pause.gameObject.activeSelf) return;
            var eye=camera.transform;
            var offset=new Vector3(.39f,.27f,1);
            float distance=RoomDistance(eye.position,eye.rotation*offset,pauseDistance);
            pausePanel.SetPositionAndRotation(eye.TransformPoint(offset*distance),eye.rotation);
            pausePanel.localScale=Vector3.one*(distance*.00087f);
        }

        float RoomDistance(Vector3 position,Vector3 direction,float desired)
        {
            float Limit(float p,float d) => (wallLimit-p*Mathf.Sign(d))/(Mathf.Abs(d)+.01f);
            return Mathf.Max(.32f,Mathf.Min(desired,Limit(position.x,direction.x),Limit(position.z,direction.z)));
        }

        public void SetPaused(ColorRunScoreManager run)
        {
            Present(null);
            title.text="PAUSED";
            detail.text=$"LEVEL {run.Level.CurrentLevel}     SCORE : {run.Points}/{run.Level.TargetScore}     LIVES : {run.Life.Lives}";
            play.gameObject.SetActive(false);
            help.gameObject.SetActive(false);
            best.gameObject.SetActive(false);
            resume.gameObject.SetActive(true);
            restart.gameObject.SetActive(true);
            ((RectTransform)back.transform).anchoredPosition=Vector2.down*138;
        }
        int lastPoints = -1, lastTime = -1, lastLives = -1, lastLevel = -1;
        bool lastProtected;
        [SerializeField, HideInInspector] Image[] hearts;
        [SerializeField, HideInInspector] Text feedback;
        Image curtain;
        Sprite heart;
        public bool HasHearts => hearts != null && hearts.Length == 5;
        public static int Best => PlayerPrefs.GetInt("ColorRun.Best");
        const string Instructions = "Collect blue lights. Five lives. Red costs one life!\nLeft stick moves. Aim at any tile and press A. Right stick turns. B pauses.";

        public void Build(Transform parent, Camera view, float wall)
        {
            T Item<T>(Transform root, string label, float y, float width, float height) where T : Component
            {
                var obj = new GameObject(label, typeof(RectTransform));
                var rect = (RectTransform)obj.transform;
                rect.SetParent(root,false);
                rect.sizeDelta = new Vector2(width,height);
                rect.anchoredPosition = Vector2.up*y;
                return obj.AddComponent<T>();
            }
            RectTransform Panel(string label,float scale,float height)
            {
                var canvas = Item<Canvas>(parent,label,0,900,height);
                canvas.renderMode = RenderMode.WorldSpace;
                canvas.worldCamera = view;
                canvas.transform.localScale = Vector3.one*scale;
                var panel = Item<Image>(canvas.transform,"Glass",0,900,height);
                panel.color = new Color(.018f,.032f,.086f,.98f);
                panel.raycastTarget = false;
                return (RectTransform)canvas.transform;
            }
            Text Label(Transform root,string label,float y,int size,float width=880)
            {
                var t = Item<Text>(root,label,y,width,100);
                t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                t.fontSize = size;
                t.alignment = TextAnchor.MiddleCenter;
                t.text = label;
                t.raycastTarget = false;
                return t;
            }
            Button Action(string label,float y)
            {
                var img = Item<Image>(menu,label,y,530,68);
                img.color = new Color(.08f,.35f,.57f);
                var button = img.gameObject.AddComponent<Button>();
                button.targetGraphic = img;
                Label(img.transform,label,0,30,510);
                return button;
            }
            menu = Panel("Color Run Menu",.0022f,620);
            menu.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();

            title = Label(menu,"COLOR RUN VR",232,60);
            title.color = new Color(.18f,1,.8f);
            detail = Label(menu,Instructions,133,22);
            play = Action("PLAY",32);
            help = Action("HOW TO PLAY",-53);
            best = Action("BEST SCORE",-138);
            back = Action("BACK TO ARCADE",-223);
            var screen = Panel("Wall scoreboard",.0045f,340);
            screen.position = new Vector3(0,3,wall-.18f);
            score = Label(screen,"CURRENT LEVEL 1     SCORE : 0/10",92,29);
            score.rectTransform.sizeDelta = new Vector2(880,132);
            Label(screen,"LIVES",0,27,150).rectTransform.anchoredPosition = new Vector2(-155,-25);
            hearts = new Image[5];
            for (int i=0;i<5;i++)
            {
                hearts[i] = Item<Image>(screen,"Heart "+(i+1),-25,40,40);
                hearts[i].rectTransform.anchoredPosition = new Vector2(-55+55*i,-25);
                hearts[i].raycastTarget = false;
            }
            feedback = Label(screen,"",-80,27);
            feedback.color = new Color(1,.08f,.15f);
            Item<Image>(screen,"Track",-130,800,16).color = Color.gray;
            progress = Item<Image>(screen,"Progress",-130,800,16);
            progress.color = title.color;
            progress.rectTransform.pivot = new Vector2(0,.5f);
            progress.rectTransform.anchoredPosition = new Vector2(-400,-130);
        }

        public void Bind(ColorRunGameManager game, Camera view)
        {
            camera = view;
            detail.fontSize=20;
            wallLimit=game.grid.Wall-.15f;
            BuildPause(view);
            pausePanel=(RectTransform)pause.transform.parent;
            foreach (var panel in new[]{menu,pausePanel})
            {
                var world=panel.GetComponent<Canvas>();
                world.renderMode=RenderMode.WorldSpace;
                world.worldCamera=view;
                if (!panel.TryGetComponent<TrackedDeviceGraphicRaycaster>(out var caster))
                    caster=panel.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
                caster.enabled=true;
                foreach (var button in panel.GetComponentsInChildren<Button>(true))
                {
                    button.image.raycastTarget=true;
                    button.GetComponentInChildren<Text>(true).raycastTarget=false;
                }
            }
            pause.onClick.AddListener(game.Pause);
            resume.onClick.AddListener(game.Resume);
            restart.onClick.AddListener(game.Play);
            var texture = new Texture2D(64,64,TextureFormat.RGBA32,false);
            for (int y=0;y<64;y++)
            for (int x=0;x<64;x++)
            {
                float u=(x-31.5f)/26, v=(y-30)/26f;
                float a=u*u+v*v-1;
                texture.SetPixel(x,y,a*a*a<=u*u*v*v*v ? Color.white : Color.clear);
            }
            texture.Apply();
            heart = Sprite.Create(texture,new Rect(0,0,64,64),Vector2.one*.5f);
            foreach (var h in hearts) h.sprite = heart;
            var canvas = new GameObject("Comfort fade",typeof(RectTransform),typeof(Canvas)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.transform.SetParent(view.transform,false);
            canvas.transform.localPosition = Vector3.forward*(view.nearClipPlane+.04f);
            canvas.transform.localScale = Vector3.one*.05f;
            canvas.sortingOrder = 200;
            curtain = canvas.gameObject.AddComponent<Image>();
            curtain.raycastTarget = false;
            Fade(0);
            play.onClick.AddListener(game.Play);
            back.onClick.AddListener(game.Back);
            best.onClick.AddListener(() => detail.text = "BEST SCORE   " + Best);
            help.onClick.AddListener(() => detail.text = Instructions +
                (Application.isEditor ? "\nWASD / ZQSD   -   Click tile / Space   -   Hold RMB to look   -   P pauses" : ""));
            detail.text = "Collect blue lights to advance. Stay on green and avoid red!";
        }

        public void Present(ColorRunScoreManager result)
        {
            pause.gameObject.SetActive(false);
            menu.gameObject.SetActive(true);
            var eye=camera.transform;
            float d=RoomDistance(eye.position,eye.forward,2.1f);
            menu.SetPositionAndRotation(eye.position+eye.forward*d,eye.rotation);
            menu.localScale=Vector3.one*(.0022f*d/2.1f);
            if (result == null) return;
            title.text = "GAME OVER";
            detail.text = $"LEVEL REACHED : {result.Level.CurrentLevel}\nTOTAL SCORE : {result.Total}     BEST SCORE : {Best}";
            play.GetComponentInChildren<Text>().text = "RESTART";
            help.gameObject.SetActive(false);
            best.gameObject.SetActive(false);
            back.GetComponent<RectTransform>().anchoredPosition = Vector2.down*65;
        }

        public bool MouseClick()
        {
            if (Mouse.current?.leftButton.wasPressedThisFrame != true) return false;
            if (pause.isActiveAndEnabled && pause.IsInteractable() && RectTransformUtility.RectangleContainsScreenPoint(
                (RectTransform)pause.transform,Mouse.current.position.ReadValue(),camera))
            {
                pause.onClick.Invoke();
                return true;
            }
            if (!menu.gameObject.activeInHierarchy) return false;
            foreach (var b in menu.GetComponentsInChildren<Button>())
                if (b.isActiveAndEnabled && b.IsInteractable() && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)b.transform,
                    Mouse.current.position.ReadValue(),camera))
                {
                    b.onClick.Invoke();
                    break;
                }
            // An open menu also captures clicks in the gaps between buttons.
            return true;
        }

        public void Fade(float amount,bool damage = false)
        {
            curtain.color = new Color(damage ? .025f+.42f*(1-amount) : .025f,.015f,.035f,amount);
            curtain.enabled = amount>0;
        }

        public void Count(int level,int seconds)
        {
            menu.gameObject.SetActive(true);
            play.gameObject.SetActive(false);
            back.gameObject.SetActive(false);
            help.gameObject.SetActive(false);
            best.gameObject.SetActive(false);
            title.text = "LEVEL " + level;
            detail.text = seconds.ToString();
        }

        public void Hide()
        {
            menu.gameObject.SetActive(false);
            resume.gameObject.SetActive(false);
            restart.gameObject.SetActive(false);
            pause.gameObject.SetActive(true);
            PositionPause();
            play.gameObject.SetActive(true);
            back.gameObject.SetActive(true);
        }

        public void Display(ColorRunScoreManager run,float time)
        {
            int level = run.Level.CurrentLevel;
            bool immune = run.Life.Protected(time) && !run.Lost;
            if (lastLevel==level && lastPoints==run.Points && lastTime==(int)time &&
                lastLives==run.Life.Lives && lastProtected==immune) return;
            lastLevel=level;
            lastPoints=run.Points;
            lastTime=(int)time;
            lastLives=run.Life.Lives;
            lastProtected=immune;
            score.text = $"CURRENT LEVEL : {level}       SCORE : {run.Points}/{run.Level.TargetScore}\nTOTAL SCORE : {run.Total}       BEST SCORE : {Mathf.Max(run.Total,Best)}\nTIME : {lastTime/60:00}:{lastTime%60:00}";
            for (int i=0;i<5;i++) hearts[i].color = i<lastLives ? new Color(1,.12f,.28f) : Color.gray;
            feedback.text = immune ? "-1 LIFE    /    SHIELD ACTIVE" : "";
            progress.rectTransform.localScale = new Vector3(run.Points/(float)run.Level.TargetScore,1,1);
        }

        public void Dispose()
        {
            if (!heart) return;
            Object.Destroy(heart.texture);
            Object.Destroy(heart);
        }
    }
}
