using System;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;

namespace ArcadeVR
{
    sealed class ArcadeMenuView
    {
        static readonly Color Navy = new Color32(16, 22, 39, 255);
        static readonly Color Card = new Color32(22, 30, 50, 255);
        static readonly Color Outline = new Color32(43, 53, 77, 255);
        static readonly Color White = new Color32(248, 250, 255, 255);
        static readonly Color Muted = new Color32(182, 193, 214, 255);
        static readonly Color Play = new Color32(20, 91, 115, 255);
        static readonly Color Hover = new Color32(29, 132, 155, 255);
        static readonly Color Soon = new Color32(46, 56, 80, 255);

        readonly RectTransform canvas;
        readonly Sprite rounded;
        readonly Font font;

        internal ArcadeMenuView(Transform parent, Sprite rounded, Font font)
        {
            this.rounded = rounded;
            this.font = font;
            var root = new GameObject("ARCADE VR menu", typeof(RectTransform), typeof(Canvas));
            canvas = (RectTransform)root.transform;
            canvas.SetParent(parent, false);
            canvas.localPosition = new Vector3(0f, 1.48f, 0.48f);
            canvas.localScale = Vector3.one * 0.0038f;
            canvas.sizeDelta = new Vector2(1140f, 730f);
            root.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            AddShape(canvas, "Navy backdrop", 0, 0, 1140, 730, Navy);
            AddText(canvas, "ARCADE VR", 0, 313, 1080, 66, 60, White, true);
            AddText(canvas, "Choose your adventure", 0, 256, 1080, 49, 32, Muted);
        }

        internal Collider AddCard(float x, string title, Texture2D preview, Action onPlay = null)
        {
            RectTransform card = AddShape(canvas, title + " card", x, -56, 350, 555, Outline).rectTransform;
            AddShape(card, "Card background", 0, 0, 346, 551, Card);
            Image frame = AddShape(card, "Rounded preview", 0, 67, 330, 395, Color.white);
            var mask = frame.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = false;
            RawImage image = Item(frame.rectTransform, "Preview image", 0, 0, 330, 395).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            image.texture = preview;
            if (preview != null)
            {
                float sourceAspect = (float)preview.width / preview.height;
                float targetAspect = 330f / 395f;
                float width = Mathf.Min(1f, targetAspect / sourceAspect);
                float height = Mathf.Min(1f, sourceAspect / targetAspect);
                image.uvRect = new Rect((1f-width)*0.5f, (1f-height)*0.5f, width, height);
            }

            AddText(card, title, -149, -161, 300, 49, 35, White, true, TextAnchor.MiddleLeft);
            bool available = onPlay != null;
            Image action = AddShape(card, available ? "Available" : "Coming Soon", 0, -228, 330, 58, available ? Play : Soon);
            AddText(action.rectTransform, available ? "PLAY" : "Coming Soon", 0, 0, 310, 52, 30, available ? White : Muted, true);
            if (!available)
                return null;

            var target = new GameObject("Jouer Maze");
            target.transform.SetParent(action.rectTransform, false);
            var collider = target.AddComponent<BoxCollider>();
            collider.size = new Vector3(330, 58, 5);
            var interactable = target.AddComponent<XRSimpleInteractable>();
            interactable.selectEntered.AddListener(_ => onPlay());
            interactable.hoverEntered.AddListener(_ => action.color = Hover);
            interactable.hoverExited.AddListener(_ => action.color = interactable.isHovered ? Hover : Play);
            return collider;
        }

        Image AddShape(RectTransform parent, string name, float x, float y, float w, float h, Color color)
        {
            Image image = Item(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = rounded;
            image.type = Image.Type.Sliced;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        void AddText(RectTransform parent, string value, float x, float y, float w, float h, int size, Color color,
            bool bold = false, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            Text text = Item(parent, value, x, y, w, h).gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            text.color = color;
            text.alignment = alignment;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.text = value;
            if (alignment == TextAnchor.MiddleLeft)
                text.rectTransform.pivot = new Vector2(0, 0.5f);
        }

        static RectTransform Item(RectTransform parent, string name, float x, float y, float w, float h)
        {
            var item = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            item.SetParent(parent, false);
            item.anchoredPosition = new Vector2(x, y);
            item.sizeDelta = new Vector2(w, h);
            return item;
        }
    }
}
