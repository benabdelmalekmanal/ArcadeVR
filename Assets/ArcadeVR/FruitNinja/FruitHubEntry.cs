using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;

namespace ArcadeVR.Fruit
{
    public sealed class FruitHubEntry : MonoBehaviour
    {
        const string ScenePath = "Assets/ArcadeVR/FruitNinja/FruitNinjaGame.unity";
        Collider target;
        Camera view;
        bool loading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            SceneManager.sceneLoaded -= AddEntry;
            SceneManager.sceneLoaded += AddEntry;
        }

        static void AddEntry(Scene scene, LoadSceneMode mode)
        {
            if (scene.path != MazeGame.HubPath)
                return;

            foreach (var root in scene.GetRootGameObjects())
            foreach (var rect in root.GetComponentsInChildren<RectTransform>(true))
            {
                if (rect.name != "FRUIT NINJA VR card")
                    continue;
                var action = rect.Find("Coming Soon") as RectTransform;
                if (action == null || action.GetComponent<FruitHubEntry>() != null)
                    return;
                action.gameObject.AddComponent<FruitHubEntry>();
                return;
            }
        }

        void Awake()
        {
            var graphic = GetComponent<Image>();
            graphic.raycastTarget = true;
            GetComponentInChildren<Text>().text = "PLAY";
            var button = gameObject.AddComponent<Button>();
            button.targetGraphic = graphic;
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(Open);
            view = GetComponentInParent<Canvas>().worldCamera;

            var proxy = new GameObject("Jouer Fruit Ninja");
            proxy.transform.SetParent(transform, false);
            var rect = (RectTransform)transform;
            var hitbox = proxy.AddComponent<BoxCollider>();
            hitbox.size = new Vector3(rect.rect.width, rect.rect.height, 5f);
            hitbox.center = Vector3.forward * 5f;
            target = hitbox;
            proxy.AddComponent<XRSimpleInteractable>().selectEntered.AddListener(_ => Open());
        }

        void Update()
        {
            if (Application.isEditor && !loading && view != null && Mouse.current?.leftButton.wasPressedThisFrame == true &&
                Physics.Raycast(view.transform.position, view.transform.forward, out var hit, 18f) && hit.collider == target)
                Open();
        }

        void Open()
        {
            if (loading)
                return;
            loading = true;
            StartCoroutine(LoadAfterInput());
        }

        IEnumerator LoadAfterInput()
        {
            yield return null;
            MazeGame.Load(ScenePath);
        }
    }
}
