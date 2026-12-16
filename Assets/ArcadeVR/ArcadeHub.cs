using System;
using System.Collections;
using System.Collections.Generic;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace ArcadeVR
{
    public sealed class ArcadeHub : MonoBehaviour
    {
        enum Game { Hub, Targets, Memory, Rings }

        [SerializeField] XROrigin rig;
        [SerializeField] GameObject simulator;
        [SerializeField] Texture2D mazePreview;
        [SerializeField] Texture2D fruitPreview;
        [SerializeField] Texture2D whackPreview;
        [SerializeField] Sprite roundedPanel;
        [SerializeField] GameObject hubMenu;
        [SerializeField] Collider mazePlayButton;

#if UNITY_EDITOR
        [ContextMenu("Bake ArcadeHub menu into scene")]
        public void BakeMenu()
        {
            if (Application.isPlaying || (hubMenu != null && hubMenu.TryGetComponent<TrackedDeviceGraphicRaycaster>(out _)))
                return;

            UnityEditor.Undo.RecordObject(this, "Bake ArcadeHub menu");
            if (hubMenu == null)
            {
                CreateMenu(Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
                UnityEditor.Undo.RegisterCreatedObjectUndo(hubMenu, "Bake ArcadeHub menu");
            }
            else
            {
                AddTrackedPlayButton();
            }
            UnityEditor.EditorUtility.SetDirty(this);
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
        }
#endif

        void CreateMenu(Font menuFont)
        {
            var menu = new ArcadeMenuView(transform, roundedPanel, menuFont);
            hubMenu = menu.Root;
            hubMenu.GetComponent<Canvas>().worldCamera = rig.Camera;
            mazePlayButton = menu.AddCard(-365, "MAZE VR", mazePreview, true);
            menu.AddCard(0, "FRUIT NINJA VR", fruitPreview);
            menu.AddCard(365, "WHACK-A-MOLE VR", whackPreview);
            AddTrackedPlayButton();
        }

        void AddTrackedPlayButton()
        {
            hubMenu.AddComponent<TrackedDeviceGraphicRaycaster>();
            var action = mazePlayButton.GetComponentInParent<Image>();
            action.raycastTarget = true;
            var button = action.gameObject.AddComponent<Button>();
            button.targetGraphic = action;
            button.transition = Selectable.Transition.None;

            // Keep the legacy ray target just behind the UI so it cannot mask a trigger click.
            var box = (BoxCollider)mazePlayButton;
            box.center = Vector3.forward * box.size.z;
        }

        static readonly Color Night = new Color(0.034f, 0.048f, 0.085f);
        static readonly Color Panel = new Color(0.12f, 0.19f, 0.26f);
        static readonly Color Paper = new Color(0.92f, 0.96f, 1f);
        static readonly Color Mint = new Color(0.24f, 0.94f, 0.71f);
        static readonly Color Gold = new Color(1f, 0.70f, 0.31f);
        static readonly Color Violet = new Color(0.68f, 0.55f, 1f);
        static readonly Color[] Pads = { Mint, Gold, Violet, new Color(1f, 0.45f, 0.60f) };
        static readonly float[] PegPowers = { 0.34f, 0.57f, 0.80f };
        static readonly string[] PegNames = { "PROCHE", "MOYEN", "LOINTAIN" };

        readonly Dictionary<Collider, Action> buttons = new Dictionary<Collider, Action>();
        readonly Dictionary<Color, Material> materials = new Dictionary<Color, Material>();
        readonly List<int> pattern = new List<int>();
        readonly Renderer[] tiles = new Renderer[4];
        readonly Vector3[] pegs = new Vector3[3];

        Shader shader;
        Font font;
        Transform page;
        GameObject reticle;
        LineRenderer[] simulatorRays;
        Game game;
        Text status;
        Text progress;
        bool desktop;
        bool openingGame;
        RectTransform whackAction;
        bool finished;
        bool locked;
        int score;
        int turns;
        int cursor;
        int lit;
        float deadline;
        float meterStart;

        void Awake()
        {
            shader = Shader.Find("Universal Render Pipeline/Lit");
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            desktop = Application.isEditor;
            Room();
            var hud = CanvasAt("Viseur", Vector3.zero, transform, true);
            Write(hud, "+", 26, Paper, 40, 40);
            reticle = hud.gameObject;
            reticle.SetActive(desktop);
            // The legacy projetvrjeu scene shares this component without a baked menu.
            if (hubMenu == null)
                CreateMenu(font);
            var play = mazePlayButton.GetComponent<XRSimpleInteractable>();
            var action = mazePlayButton.GetComponentInParent<Image>();
            Color normal = action.color;
            action.GetComponent<Button>().onClick.AddListener(PlayMaze);
            play.selectEntered.AddListener(_ => PlayMaze());
            play.hoverEntered.AddListener(_ => action.color = ArcadeMenuView.Hover);
            play.hoverExited.AddListener(_ => action.color = play.isHovered ? ArcadeMenuView.Hover : normal);
            BindWhack();
            Open(Game.Hub);
        }

        void BindWhack()
        {
            var card = hubMenu.transform.Find("WHACK-A-MOLE VR card");
            if (!card) return;
            var preview = card.GetComponentInChildren<RawImage>(true);
            if (whackPreview) preview.texture = whackPreview;
            // Identical 3:4 windows keep the full portrait and crop the landscape
            // textures symmetrically. The existing card and button bounds stay fixed.
            foreach(var name in new[]{"MAZE VR","FRUIT NINJA VR","WHACK-A-MOLE VR"})
            {
                var item=hubMenu.transform.Find(name+" card");
                var image=item.GetComponentInChildren<RawImage>(true);
                var frame=(RectTransform)image.transform.parent;
                frame.sizeDelta=image.rectTransform.sizeDelta=new Vector2(306,408);
                frame.anchoredPosition=Vector2.up*60;
                image.rectTransform.anchoredPosition=Vector2.zero;
                if(image.texture)
                {
                    float aspect=(float)image.texture.width/image.texture.height;
                    float w=Mathf.Min(1,.75f/aspect), h=Mathf.Min(1,aspect/.75f);
                    image.uvRect=new Rect((1-w)/2,(1-h)/2,w,h);
                }
                var title=item.Find(name).GetComponent<Text>();
                title.fontSize=29;
                title.alignment=TextAnchor.MiddleCenter;
                title.rectTransform.pivot=Vector2.one*.5f;
                title.rectTransform.anchoredPosition=Vector2.down*171;
                title.rectTransform.sizeDelta=new Vector2(330,48);
                var play=(item.Find("Available") ?? item.Find("Coming Soon")).GetComponent<Image>();
                play.color=new Color32(20,91,115,255);
                play.GetComponentInChildren<Text>().color=new Color32(248,250,255,255);
            }
            var action = (card.Find("Available") ?? card.Find("Coming Soon")).GetComponent<Image>();
            action.name = "Available";
            whackAction = action.rectTransform;
            action.raycastTarget = true;

            var label = action.GetComponentInChildren<Text>();
            label.text = "PLAY";

            var button = action.gameObject.AddComponent<Button>();
            button.targetGraphic = action;
            button.onClick.AddListener(PlayWhack);
        }

        public void PlayMaze() => OpenScene(MazeGame.ScenePath);
        void PlayWhack() => OpenScene(WhackAMole.WhackAMoleGameManager.SceneName);

        void OpenScene(string path)
        {
            if (openingGame)
                return;
            openingGame = true;
            StartCoroutine(LoadAfterInput(path));
        }

        IEnumerator LoadAfterInput(string path)
        {
            // Let the pointer event finish before the scene loader removes the simulator devices.
            yield return null;
            if (path != WhackAMole.WhackAMoleGameManager.SceneName)
            {
                MazeGame.Load(path);
                yield break;
            }

            // Release the hub simulated devices before the game chooses PC or headset input.
            foreach (var modality in rig.transform.root.GetComponentsInChildren<UnityEngine.XR.Interaction.Toolkit.Inputs.XRInputModalityManager>())
                modality.enabled = false;
            if (simulator) simulator.SetActive(false);
            WhackAMole.WhackAMoleGameManager.Launch();
        }

        void OnDestroy()
        {
            foreach (Material material in materials.Values)
                Destroy(material);
        }

        IEnumerator Start()
        {
            if (!Application.isEditor || simulator == null)
                yield break;
            // Let the XR rig finish initialization before it sees the simulated devices.
            yield return null;
            simulator.SetActive(true);
            yield return null;
            foreach (var controller in rig.GetComponentsInChildren<ActionBasedController>(true))
                foreach (var renderer in controller.GetComponentsInChildren<Renderer>(true))
                    if (!(renderer is LineRenderer))
                        renderer.forceRenderingOff = true;
            if (desktop)
            {
                var center=hubMenu.transform.position;
                center.x=rig.Camera.transform.position.x;
                hubMenu.transform.position=center;
            }
            simulatorRays = rig.GetComponentsInChildren<LineRenderer>(true);
            UpdateSimulatorRays();
        }

        void UpdateSimulatorRays()
        {
            if (simulatorRays == null)
                return;
            foreach (var line in simulatorRays)
                line.forceRenderingOff = desktop;
        }

        void Update()
        {
            if (game == Game.Targets && !finished)
            {
                if (Time.time >= deadline)
                    End("Temps écoulé. Résultat : " + score + " / 8 cibles.");
                else
                    TargetProgress();
            }
            if (game == Game.Rings && !locked && !finished)
                MeterProgress();

            if (!Application.isEditor)
                return;
            if (Keyboard.current?.f2Key.wasPressedThisFrame == true)
            {
                desktop = !desktop;
                reticle.SetActive(desktop);
                UpdateSimulatorRays();
            }
            if (!desktop || Mouse.current?.leftButton.wasPressedThisFrame != true)
                return;
            Transform eye = rig.Camera.transform;
            if (game == Game.Hub && whackAction &&
                (RectTransformUtility.RectangleContainsScreenPoint(whackAction, Mouse.current.position.ReadValue(), rig.Camera) ||
                 RectTransformUtility.RectangleContainsScreenPoint(whackAction, rig.Camera.pixelRect.center, rig.Camera)))
            {
                PlayWhack();
                return;
            }
            if (Physics.Raycast(eye.position, eye.forward, out RaycastHit hit, 18f) &&
                buttons.TryGetValue(hit.collider, out Action press))
                press();
        }

        void Room()
        {
            Block(transform, "Sol", new Vector3(0,-0.15f,1), new Vector3(12,0.3f,15), Night);
            Block(transform, "Mur du fond", new Vector3(0,2.45f,5.8f), new Vector3(12,4.9f,0.25f), Night);
            Block(transform, "Mur gauche", new Vector3(-5.95f,2.45f,1), new Vector3(0.25f,4.9f,10), Night);
            Block(transform, "Mur droit", new Vector3(5.95f,2.45f,1), new Vector3(0.25f,4.9f,10), Night);
            Block(transform, "Plafond", new Vector3(0,4.92f,1), new Vector3(12,0.20f,10), Night);
            foreach (float x in new[] { -4.7f, 4.7f })
            {
                Block(transform, "Bande lumineuse", new Vector3(x,3.94f,5.57f), new Vector3(1.6f,0.08f,0.06f), Mint);
                Block(transform, "Bordure de sol", new Vector3(x,0.012f,0.9f), new Vector3(0.05f,0.02f,8.7f), Violet);
            }
        }

        void Open(Game next)
        {
            StopAllCoroutines();
            if (page != null)
            {
                page.gameObject.SetActive(false);
                Destroy(page.gameObject);
            }
            buttons.Clear();
            page = null;
            hubMenu.SetActive(next == Game.Hub);
            game = next;
            locked = finished = false;
            turns = score = cursor = 0;
            pattern.Clear();

            if (game == Game.Hub)
            {
                buttons.Add(mazePlayButton, PlayMaze);
                return;
            }

            page = new GameObject(next.ToString()).transform;
            page.SetParent(transform, false);
            string title = game == Game.Targets ? "TIR AUX CIBLES" :
                game == Game.Memory ? "MÉMOIRE LUMINEUSE" : "LANCER D’ANNEAUX";
            Label(title, new Vector3(0,3.76f,5.54f), 6,0.70f,143,Paper);
            status = Label("", new Vector3(0,3.12f,5.48f), 8,0.41f,100,Paper);
            progress = Label("", new Vector3(0,2.68f,5.47f), 8,0.33f,90,Mint);
            Button("Retour", "RETOUR À LA SALLE", new Vector3(0,0.55f,2.20f),
                new Vector3(2.23f,0.38f,0.19f), Panel, () => Open(Game.Hub));
            switch (game)
            {
                case Game.Targets: LoadTargets(); break;
                case Game.Memory: LoadMemory(); break;
                case Game.Rings: LoadRings(); break;
            }
        }

        void LoadTargets()
        {
            for (int i = 0; i < tiles.Length; i++)
            {
                int slot = i;
                Vector3 at = new Vector3((i - 1.5f) * 1.12f, 1.57f + (i % 2) * 0.51f, 4.65f);
                tiles[i] = Button("Cible " + i, "●", at, new Vector3(0.87f,0.72f,0.19f),
                    Panel, () => HitTarget(slot));
            }
            deadline = Time.time + 25f;
            lit = UnityEngine.Random.Range(0, tiles.Length);
            LightTile(lit, Mint);
            status.text = "Touchez la cible allumée.";
            TargetProgress();
        }

        void HitTarget(int target)
        {
            if (finished)
                return;
            if (Time.time >= deadline)
            {
                End("Temps écoulé. Résultat : " + score + " / 8 cibles.");
                return;
            }
            if (target != lit)
            {
                status.text = "Visez la cible verte.";
                return;
            }
            LightTile(lit, Panel);
            score++;
            TargetProgress();
            if (score == 8)
            {
                End("Série réussie. Résultat : 8 / 8 cibles.");
                return;
            }
            lit = NextTile(lit);
            LightTile(lit, Mint);
            status.text = "Touché. Visez la nouvelle cible.";
        }

        void TargetProgress() =>
            progress.text = score + " / 8 cibles     •     " +
                Mathf.CeilToInt(Mathf.Max(0, deadline - Time.time)) + " s";

        void LoadMemory()
        {
            for (int i = 0; i < tiles.Length; i++)
            {
                int pad = i;
                tiles[i] = Button("Touche " + i, (i+1).ToString(), new Vector3((i-1.5f)*1.13f,1.67f,4.55f),
                    new Vector3(0.89f,0.76f,0.2f), Panel, () => Recall(pad));
                Block(page, "Repère de touche", new Vector3((i-1.5f)*1.13f,1.16f,4.47f),
                    new Vector3(0.89f,0.08f,0.1f), Pads[i]);
            }
            pattern.Add(UnityEngine.Random.Range(0, tiles.Length));
            GrowPattern();
            StartCoroutine(ShowPattern());
        }

        void GrowPattern() => pattern.Add(NextTile(pattern[pattern.Count - 1]));

        int NextTile(int previous) =>
            (previous + UnityEngine.Random.Range(1, tiles.Length)) % tiles.Length;

        IEnumerator ShowPattern()
        {
            locked = true;
            cursor = 0;
            status.text = "Observez l’ordre des touches.";
            progress.text = "Manche " + (score+1) + " / 3  •  " + pattern.Count + " touches";
            yield return new WaitForSeconds(0.7f);
            foreach (int step in pattern)
            {
                LightTile(step, Pads[step]);
                yield return new WaitForSeconds(0.55f);
                LightTile(step, Panel);
                yield return new WaitForSeconds(0.22f);
            }
            status.text = "Reproduisez la suite.";
            locked = false;
        }

        void Recall(int pad)
        {
            if (locked || finished)
                return;
            if (pad != pattern[cursor])
            {
                End("Suite incorrecte. Résultat : " + score + " / 3 manches.");
                return;
            }
            if (++cursor < pattern.Count)
            {
                status.text = cursor + " / " + pattern.Count + " touches correctes.";
                return;
            }
            if (++score == 3)
            {
                End("Mémoire réussie. Résultat : 3 / 3 manches.");
                return;
            }
            GrowPattern();
            StartCoroutine(ShowPattern());
        }

        void LightTile(int index, Color color) => tiles[index].sharedMaterial = MaterialFor(color);

        void LoadRings()
        {
            for (int i = 0; i < pegs.Length; i++)
            {
                int peg = i;
                float x = (i-1)*1.45f;
                pegs[i] = new Vector3(x,0.85f,3.0f+i*0.71f);
                Block(page, "Socle anneaux", pegs[i] - Vector3.up*0.27f, new Vector3(0.85f,0.17f,0.83f), Panel);
                Block(page, "Piquet", pegs[i] + Vector3.up*0.17f, new Vector3(0.12f,0.52f,0.12f), Gold);
                Button("Piquet " + i, PegNames[i] + " " + Mathf.RoundToInt(PegPowers[i]*100) + "%",
                    new Vector3(x,1.72f,pegs[i].z), new Vector3(1.27f,0.47f,0.17f), Panel, () => Toss(peg));
            }
            meterStart = Time.time;
            status.text = "Visez une borne et lancez à la puissance indiquée.";
        }

        float Power() => Mathf.PingPong((Time.time-meterStart)*0.47f,1f);

        void MeterProgress() =>
            progress.text = "Puissance  " + Mathf.RoundToInt(Power()*100).ToString("00") + "%     •     " +
                turns + " / 3 lancers     •     " + score + " réussi(s)";

        void Toss(int peg)
        {
            if (locked || finished)
                return;
            locked = true;
            float power = Power();
            turns++;
            StartCoroutine(Flight(peg, power));
        }

        IEnumerator Flight(int peg, float power)
        {
            float error = power - PegPowers[peg];
            bool hits = Mathf.Abs(error) <= 0.105f;
            Vector3 start = new Vector3(0,1.26f,0.15f);
            Vector3 end = pegs[peg] + (hits ? Vector3.down*0.14f : new Vector3(0,-0.15f,error*3.8f));
            var ring = new GameObject("Anneau lancé");
            ring.transform.SetParent(page,false);
            var line = ring.AddComponent<LineRenderer>();
            line.loop = true;
            line.useWorldSpace = false;
            line.positionCount = 36;
            line.widthMultiplier = 0.063f;
            line.numCornerVertices = 3;
            line.sharedMaterial = MaterialFor(hits ? Mint : Gold);
            for (int i = 0; i < line.positionCount; i++)
            {
                float angle = i * 2f * Mathf.PI / line.positionCount;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*0.245f);
            }
            for (float t = 0f; t < 1f; t += Time.deltaTime / 0.92f)
            {
                ring.transform.position = Vector3.Lerp(start,end,t) + Vector3.up*(4f*t*(1f-t));
                yield return null;
            }
            ring.transform.position = end;
            if (hits)
                score++;
            progress.text = turns + " / 3 lancers     •     " + score + " réussi(s)";
            if (turns == 3)
                End("Résultat : " + score + " / 3 anneaux placés.");
            else
            {
                status.text = hits ? "Anneau placé. Préparez le prochain lancer." :
                    error < 0 ? "Trop court. Attendez une puissance plus élevée." :
                    "Trop long. Lancez à une puissance plus faible.";
                locked = false;
            }
        }

        void End(string message)
        {
            finished = true;
            status.text = message;
        }

        Renderer Button(string id, string label, Vector3 position, Vector3 scale, Color color,
            Action press, Color? ink = null)
        {
            GameObject block = Block(page,id,position,scale,color);
            block.AddComponent<XRSimpleInteractable>().selectEntered.AddListener(_ => press());
            buttons.Add(block.GetComponent<Collider>(),press);
            Label(label, position - Vector3.forward*(scale.z*0.5f+0.014f), scale.x*0.95f,scale.y,
                Mathf.RoundToInt(scale.y*168f), ink ?? Paper);
            return block.GetComponent<Renderer>();
        }

        Text Label(string value, Vector3 position, float width, float height, int size, Color color) =>
            Write(CanvasAt(value,position,page), value,size,color,width*500f,height*500f);

        RectTransform CanvasAt(string title, Vector3 position, Transform parent, bool overlay = false)
        {
            var go = new GameObject(title,typeof(RectTransform),typeof(Canvas));
            RectTransform rect = (RectTransform)go.transform;
            rect.SetParent(parent,false);
            Canvas canvas = go.GetComponent<Canvas>();
            canvas.renderMode = overlay ? RenderMode.ScreenSpaceOverlay : RenderMode.WorldSpace;
            if (overlay)
                canvas.sortingOrder = 40;
            else
            {
                rect.position = position;
                rect.localScale = Vector3.one*0.002f;
            }
            return rect;
        }

        Text Write(RectTransform parent, string value, int size, Color color, float width, float height)
        {
            var go = new GameObject("Texte",typeof(RectTransform),typeof(Text));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent,false);
            rect.sizeDelta = new Vector2(width,height);
            Text text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.text = value;
            text.alignment = TextAnchor.MiddleCenter;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            return text;
        }

        GameObject Block(Transform parent, string title, Vector3 position, Vector3 scale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = title;
            go.transform.SetParent(parent,false);
            go.transform.position = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = MaterialFor(color);
            return go;
        }

        Material MaterialFor(Color color)
        {
            if (!materials.TryGetValue(color,out Material material))
            {
                material = new Material(shader) { color = color };
                materials.Add(color, material);
            }
            return material;
        }
    }
}


