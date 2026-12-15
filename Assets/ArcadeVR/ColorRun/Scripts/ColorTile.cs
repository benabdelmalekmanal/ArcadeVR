using UnityEngine;

namespace ArcadeVR.ColorRun
{
    public sealed class ColorTile
    {
        readonly Renderer surface;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        Color current, target;
        public ColorTile(Renderer renderer) => surface = renderer;
        public void Paint(Color color, float delta)
        {
            target = color;
            if (current == target) return;
            // Fade through black instead of mixing red with green.
            bool changingHue = (target.r>.8f && (current.g>.09f || current.b>.16f)) ||
                (target.g>.8f && (current.r>.1f || current.b>.46f)) ||
                (target.b>.9f && (current.r>.1f || current.g>.48f));
            current = Color.Lerp(current, changingHue && delta<1 ? Color.black : target, delta);
            if (((Vector4)(current - target)).sqrMagnitude < .0001f) current = target;
            block.SetColor("_BaseColor", current);
            surface.SetPropertyBlock(block);
        }
    }
}
