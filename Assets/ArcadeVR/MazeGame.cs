using System;
using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.XR.Interaction.Toolkit.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Simulation;

namespace ArcadeVR
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class MazeGame : MonoBehaviour
    {
        public const string ScenePath = "Assets/ArcadeVR/MazeGame.unity";
        public const string HubPath = "Assets/ArcadeVR/ArcadeHub.unity";

        static AsyncOperation loading;

        [SerializeField] XROrigin rig;
        [SerializeField] GameObject simulator;
        [SerializeField] Collider finish;
        [SerializeField] XRSimpleInteractable chest;
        [SerializeField] Transform lid;
        [SerializeField] GameObject exitGate;
        [SerializeField] float speed = 2.8f;

        CharacterController body;
        Transform welcome;
        Collider startButton;
        Text objective;
        RectTransform menuButton;
        Material menuMaterial;
        Material panelMaterial;
        Material buttonMaterial;
        ActionBasedContinuousMoveProvider[] movement;
        bool[] movementEnabled;
        Transform result;
        Collider replay;
        Collider back;
        bool desktop;
        bool started;
        bool completed;
        bool hasGoldKey;
        int ordinaryKeys;
        Text feedback;
        float feedbackUntil;

        internal bool IsRunning => started && !completed;

        void OnEnable() => chest.selectEntered.AddListener(OnChestSelected);
        void OnDisable() => chest.selectEntered.RemoveListener(OnChestSelected);

        void Awake()
        {
            body = GetComponent<CharacterController>();
            desktop = Application.isEditor;
        }

        void Start()
        {
            movement = rig.GetComponentsInChildren<ActionBasedContinuousMoveProvider>(true);
            movementEnabled = new bool[movement.Length];
            for (int i = 0; i < movement.Length; i++)
            {
                movementEnabled[i] = movement[i].enabled;
                movement[i].enabled = false;
            }
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            panelMaterial = new Material(unlit) { color = new Color(0.04f, 0.09f, 0.14f) };
            buttonMaterial = new Material(unlit) { color = new Color(0.38f, 0.92f, 0.77f) };
            ShowWelcome();
            if (Application.isEditor && simulator != null)
                simulator.SetActive(true);
        }

        void OnDestroy()
        {
            Destroy(panelMaterial);
            Destroy(buttonMaterial);
            Destroy(menuMaterial);
        }

        void Update()
        {
            if (feedback != null && Time.time >= feedbackUntil)
                feedback.gameObject.SetActive(false);
            if (!Application.isEditor)
                return;
            Keyboard key = Keyboard.current;
            if (key?.f2Key.wasPressedThisFrame == true)
                desktop = !desktop;
            if (started && key != null)
            {
                Vector2 motion = new Vector2(
                    Key(key.dKey, key.rightArrowKey) - Key(key.aKey, key.leftArrowKey),
                    Key(key.wKey, key.upArrowKey) - Key(key.sKey, key.downArrowKey));
                Move(motion);
            }
            if (desktop && Mouse.current?.leftButton.wasPressedThisFrame == true)
            {
                Transform eye = rig.Camera.transform;
                if (menuButton != null && menuButton.gameObject.activeInHierarchy &&
                    RectTransformUtility.RectangleContainsScreenPoint(menuButton, Mouse.current.position.ReadValue(), rig.Camera))
                {
                    ReturnToHub();
                    return;
                }
                if (!Physics.Raycast(eye.position, eye.forward, out RaycastHit hit, 4f,
                    Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide))
                    return;
                if (hit.collider == startButton)
                    Begin();
                else if (hit.collider == replay)
                    Load(ScenePath);
                else if (hit.collider == back)
                    Load(HubPath);
                else if (hit.collider.gameObject == chest.gameObject)
                    TryOpenChest();
                else if (hit.collider.TryGetComponent(out MazeKey keyItem))
                    keyItem.Collect();
            }
        }

        void ShowWelcome()
        {
            welcome = new GameObject("Accueil du labyrinthe").transform;
            PlacePanel(welcome);
            DrawPanel(welcome, 1.32f, 0.73f);
            DrawText(welcome, "Labyrinthe", 0f, 0.21f, 1.16f, 0.15f, 71).fontStyle = FontStyle.Bold;
            DrawText(welcome, "Suis les clés repères, trouve la clé dorée et ouvre le coffre.",
                0f, 0.01f, 1.18f, 0.23f, 36);
            startButton = AddButton(welcome, "Commencer", 0f, -0.225f, 0.58f, Begin);
        }

        void Begin()
        {
            if (started)
                return;
            started = true;
            welcome.gameObject.SetActive(false);
            for (int i = 0; i < movement.Length; i++)
                movement[i].enabled = movementEnabled[i];
            objective = DrawCameraText("Clé dorée à trouver", -0.21f, 25);
            CreateMenuButton();
        }

        void CreateMenuButton()
        {
            if (FindObjectOfType<EventSystem>() == null)
                new GameObject("Maze UI", typeof(EventSystem), typeof(XRUIInputModule));

            var label = DrawText(rig.Camera.transform, "RETOUR AU MENU", 0, 0, 0.64f, 0.15f, 30, true);
            label.fontStyle = FontStyle.Bold;
            menuButton = (RectTransform)label.transform.parent;
            var canvas = menuButton.GetComponent<Canvas>();
            canvas.worldCamera = rig.Camera;
            canvas.sortingOrder = 100;
            var go = menuButton.gameObject;
            go.AddComponent<TrackedDeviceGraphicRaycaster>();
            var background = go.AddComponent<Image>();
            menuMaterial = new Material(Resources.Load<Shader>("MazeMenuOverlay"));
            background.material = label.material = menuMaterial;
            background.color = buttonMaterial.color;
            var button = go.AddComponent<Button>();
            button.targetGraphic = background;
            var colors = button.colors;
            colors.highlightedColor = new Color(1.5f, 1.1f, 1.2f);
            button.colors = colors;
            button.onClick.AddListener(ReturnToHub);
            PositionMenuButton();
        }

        void LateUpdate()
        {
            if (menuButton != null && menuButton.gameObject.activeSelf)
                PositionMenuButton();
        }

        void PositionMenuButton()
        {
            var camera = rig.Camera;
            const float depth = 0.9f;
            float top = Mathf.Min(0.8f, Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * 0.5f)) * depth;
            float right = Mathf.Min(top * camera.aspect, 0.8f * depth);
            menuButton.localPosition = new Vector3(right * 0.68f, top * 0.74f, depth);
            menuButton.localScale = Vector3.one * (right * 0.51f / menuButton.rect.width);
        }

        void ReturnToHub()
        {
            if (!menuButton.gameObject.activeSelf)
                return;
            menuButton.gameObject.SetActive(false);
            StartCoroutine(ReturnAfterInput());
        }

        IEnumerator ReturnAfterInput()
        {
            yield return null;
            Load(HubPath);
        }

        static int Key(UnityEngine.InputSystem.Controls.KeyControl key,
            UnityEngine.InputSystem.Controls.KeyControl alternate) =>
            key.isPressed || alternate.isPressed ? 1 : 0;

        void Move(Vector2 input)
        {
            Vector3 forward = Vector3.ProjectOnPlane(rig.Camera.transform.forward, Vector3.up).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            body.Move((right * input.x + forward * input.y).normalized * speed * Time.deltaTime +
                Vector3.down * 2f * Time.deltaTime);
        }

        void OnTriggerEnter(Collider other)
        {
            if (other == finish && completed && result != null)
                PlacePanel(result);
        }

        internal void RecordKey(bool golden)
        {
            if (golden)
            {
                hasGoldKey = true;
                objective.text = "Clé dorée trouvée ! Continuez jusqu'au coffre.";
                return;
            }
            ordinaryKeys++;
            ShowFeedback("Clés repères ramassées : " + ordinaryKeys);
        }

        void OnChestSelected(SelectEnterEventArgs args) => TryOpenChest();

        void TryOpenChest()
        {
            if (!IsRunning)
                return;
            if (!hasGoldKey)
            {
                ShowFeedback("Trouve la clé dorée");
                return;
            }
            completed = true;
            StartCoroutine(OpenChest());
        }

        IEnumerator OpenChest()
        {
            Quaternion closed = lid.localRotation;
            Quaternion open = closed * Quaternion.Euler(105f, 0f, 0f);
            const float duration = 0.85f;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.deltaTime)
            {
                lid.localRotation = Quaternion.Slerp(closed, open, Mathf.SmoothStep(0f, 1f, elapsed / duration));
                yield return null;
            }
            lid.localRotation = open;
            exitGate.SetActive(false);
            if (feedback != null)
                feedback.gameObject.SetActive(false);
            objective.gameObject.SetActive(false);
            menuButton.gameObject.SetActive(false);
            result = new GameObject("Résultat du labyrinthe").transform;
            PlacePanel(result);
            DrawPanel(result, 1.22f, 0.49f);
            DrawText(result, "Labyrinthe terminé", 0f, 0.10f, 1.12f, 0.15f, 57).fontStyle = FontStyle.Bold;
            replay = AddButton(result, "REJOUER", -0.277f, -0.105f, 0.52f, () => Load(ScenePath));
            back = AddButton(result, "RETOUR AU MENU", 0.277f, -0.105f, 0.52f, () => Load(HubPath));
        }

        void PlacePanel(Transform panel)
        {
            Transform eye = rig.Camera.transform;
            Vector3 forward = Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
            if (forward == Vector3.zero)
                forward = rig.transform.forward;
            Vector3 view = (forward + Vector3.up * Mathf.Clamp(eye.forward.y, -0.38f, 0.38f)).normalized;
            panel.SetPositionAndRotation(eye.position + view * 1.12f, Quaternion.LookRotation(view));
        }

        void ShowFeedback(string message)
        {
            if (feedback == null)
                feedback = DrawCameraText("", -0.13f, 32);
            feedback.text = message;
            feedback.gameObject.SetActive(true);
            feedbackUntil = Time.time + 5f;
        }

        Text DrawCameraText(string value, float y, int size)
        {
            var text = DrawText(rig.Camera.transform, value, 0f, y, 1.05f, 0.13f, size, depth: 0.85f);
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.03f, 0.06f, 0.1f, 0.95f);
            outline.effectDistance = new Vector2(2f, -2f);
            return text;
        }

        void DrawPanel(Transform parent, float width, float height)
        {
            var backdrop = GameObject.CreatePrimitive(PrimitiveType.Cube);
            backdrop.name = "Fond du panneau";
            backdrop.transform.SetParent(parent, false);
            backdrop.transform.localPosition = new Vector3(0f, 0f, 0.024f);
            backdrop.transform.localScale = new Vector3(width, height, 0.035f);
            backdrop.GetComponent<Renderer>().sharedMaterial = panelMaterial;
            backdrop.GetComponent<Collider>().enabled = false;
        }

        Collider AddButton(Transform parent, string label, float x, float y, float width, Action click)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = label;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, 0f);
            go.transform.localScale = new Vector3(width, 0.145f, 0.045f);
            go.GetComponent<Renderer>().sharedMaterial = buttonMaterial;
            var buttonCollider = go.GetComponent<Collider>();
            var interactable = go.AddComponent<XRSimpleInteractable>();
            interactable.selectEntered.AddListener(_ => click());
            buttonCollider.isTrigger = true;
            DrawText(parent, label, x, y, width - 0.015f, 0.145f, label == "RETOUR AU MENU" ? 24 : 30, true).fontStyle = FontStyle.Bold;
            return buttonCollider;
        }

        static Text DrawText(Transform parent, string value, float x, float y, float width, float height, int size, bool dark = false, float depth = -0.03f)
        {
            var panel = new GameObject(value, typeof(RectTransform), typeof(Canvas));
            var canvas = panel.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rect = (RectTransform)panel.transform;
            rect.SetParent(parent,false);
            rect.localPosition = new Vector3(x,y,depth);
            rect.localScale = Vector3.one * 0.002f;
            rect.sizeDelta = new Vector2(width*500f,height*500f);
            var label = new GameObject("Texte", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(rect,false);
            var text = label.GetComponent<Text>();
            text.rectTransform.sizeDelta = rect.sizeDelta;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.color = dark ? new Color(0.04f,0.08f,0.12f) : Color.white;
            text.raycastTarget = false;
            return text;
        }

        public static void Load(string path)
        {
            if (loading != null && !loading.isDone)
                return;

            // Stop tracking callbacks on the old rig before its simulated devices are removed.
            var scene = SceneManager.GetActiveScene();
            foreach (var root in scene.GetRootGameObjects())
                foreach (var modality in root.GetComponentsInChildren<XRInputModalityManager>())
                    modality.enabled = false;
            foreach (var root in scene.GetRootGameObjects())
                foreach (var deviceSimulator in root.GetComponentsInChildren<XRDeviceSimulator>())
                    deviceSimulator.gameObject.SetActive(false);
            loading = SceneManager.LoadSceneAsync(path, LoadSceneMode.Single);
        }
    }
}


