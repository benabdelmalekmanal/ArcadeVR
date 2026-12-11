using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;

namespace ArcadeVR.Fruit
{
    [RequireComponent(typeof(XRSimpleInteractable), typeof(Image))]
    public sealed class FruitMenuButton : MonoBehaviour
    {
        [SerializeField] UnityEvent selected;
        [SerializeField] Color highlighted = new Color(1f, .52f, .10f);
        XRSimpleInteractable target;
        Image face;
        Color idle;

        void Awake()
        {
            target = GetComponent<XRSimpleInteractable>();
            face = GetComponent<Image>();
            idle = face.color;
        }

        void OnEnable()
        {
            target.selectEntered.AddListener(OnSelected);
            target.firstHoverEntered.AddListener(OnHover);
            target.lastHoverExited.AddListener(OnExit);
        }

        void OnDisable()
        {
            target.selectEntered.RemoveListener(OnSelected);
            target.firstHoverEntered.RemoveListener(OnHover);
            target.lastHoverExited.RemoveListener(OnExit);
            ResetVisual();
        }

        void OnSelected(SelectEnterEventArgs args) => StartCoroutine(PressAfterSelection());
        IEnumerator PressAfterSelection()
        {
            yield return null;
            Press();
        }
        void OnHover(HoverEnterEventArgs args) => face.color = highlighted;
        void OnExit(HoverExitEventArgs args) => ResetVisual();
        internal void ResetVisual()
        {
            if (face != null)
                face.color = idle;
        }

        internal void Press()
        {
            if (isActiveAndEnabled)
                selected.Invoke();
        }
    }
}
