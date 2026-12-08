using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;

namespace ArcadeVR
{
    [RequireComponent(typeof(XRSimpleInteractable))]
    public sealed class MazeKey : MonoBehaviour
    {
        [SerializeField] MazeGame game;
        [SerializeField] bool golden;

        XRSimpleInteractable interactable;
        bool collected;

        void Awake() => interactable = GetComponent<XRSimpleInteractable>();

        void OnEnable() => interactable.selectEntered.AddListener(OnSelected);

        void OnDisable() => interactable.selectEntered.RemoveListener(OnSelected);

        void OnSelected(SelectEnterEventArgs args) => Collect();

        internal void Collect()
        {
            if (collected || !game.IsRunning)
                return;
            collected = true;
            game.RecordKey(golden);
            gameObject.SetActive(false);
        }
    }
}
