using UnityEngine;
using UnityEngine.UI;

namespace ArcadeVR.ColorRun
{
    public static class HubCard
    {
        public static void Style(Transform menu, Sprite art)
        {
            var card = menu.Find("COLOR RUN VR card");
            if (!card) return;
            var preview = card.GetComponentInChildren<RawImage>(true);
            if (art) preview.texture = art.texture;
            // Keep the scoreboard in view as the landscape cover fills the portrait mask.
            if (preview.texture)
            {
                float ratio = 330f * preview.texture.height / (344f * preview.texture.width);
                float width = Mathf.Min(1f, ratio);
                float height = Mathf.Min(1f, 1f / ratio);
                preview.uvRect = new Rect(Mathf.Clamp(.54f - width / 2, 0, 1 - width),
                    (1 - height) / 2, width, height);
            }
            var frame = (RectTransform)preview.transform.parent;
            frame.sizeDelta = preview.rectTransform.sizeDelta = new Vector2(330,344);
            frame.anchoredPosition = Vector2.up*92;
            var title = card.Find("COLOR RUN VR").GetComponent<Text>();
            title.rectTransform.anchoredPosition = new Vector2(-149,-108);
            var description = Object.Instantiate(title,card);
            description.name = "Description";
            description.fontSize = 19;
            description.fontStyle = FontStyle.Normal;
            description.text = "Five lives. Collect 10 blue lights to clear level 1!";
            description.rectTransform.anchoredPosition = new Vector2(-149,-161);
        }
    }
}
