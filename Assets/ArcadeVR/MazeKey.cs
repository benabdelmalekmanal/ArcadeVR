using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace ArcadeVR
{
    [RequireComponent(typeof(XRGrabInteractable))]
    public sealed class MazeKey : MonoBehaviour
    {
        [SerializeField] MazeGame game;
        [SerializeField] bool golden;

        XRGrabInteractable interactable;
        bool collected;

        void Awake() => interactable = GetComponent<XRGrabInteractable>();

        void OnEnable() => interactable.selectEntered.AddListener(OnSelected);

        void OnDisable() => interactable.selectEntered.RemoveListener(OnSelected);

        void OnSelected(SelectEnterEventArgs args) => Collect();

        internal void Collect()
        {
            if (collected || !game.IsRunning)
                return;
            collected = true;
            game.RecordKey(golden);
            // Let the interaction manager finish dispatching the selection before disabling the key.
            StartCoroutine(HideAfterSelection());
        }

        System.Collections.IEnumerator HideAfterSelection()
        {
            yield return null;
            gameObject.SetActive(false);
        }
    }
}
