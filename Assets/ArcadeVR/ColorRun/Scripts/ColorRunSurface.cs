using UnityEngine;

namespace ArcadeVR.ColorRun
{
    [ExecuteAlways]
    public class ColorRunSurface : MonoBehaviour
    {
        public Color tint;
        void OnEnable() => new ColorTile(GetComponent<Renderer>()).Paint(tint,1);
    }
}
