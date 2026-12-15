using UnityEngine;

namespace ArcadeVR.ColorRun
{
    [System.Serializable]
    public class TileGridManager
    {
        public const int BoardSize = 9;
        public float Center => (Size-1)*.5f;
        [Range(.8f,2)] public float pitch = 1.2f;
        public Color off = Color.black, green = new Color(.02f,1,.42f),
            red = new Color(1,.04f,.12f), blue = new Color(.04f,.42f,1);
        [HideInInspector] public Renderer[] surfaces;
        ColorTile[] tiles;
        public int Size => BoardSize;
        public float Wall => Size * pitch / 2 + .35f;

        public void Build(Transform parent, Material material)
        {
            Renderer Box(string label, Vector3 center, Vector3 size, Color color, float yaw = 0)
            {
                var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
                obj.name = label;
                obj.transform.SetParent(parent, false);
                obj.transform.localRotation = Quaternion.Euler(0,yaw,0);
                obj.transform.localPosition = obj.transform.localRotation * center;
                obj.transform.localScale = size;
                obj.GetComponent<Collider>().enabled = label == "Floor";
                var r = obj.GetComponent<Renderer>();
                r.sharedMaterial = material;
                if (!label.StartsWith("Tile "))
                    obj.AddComponent<ColorRunSurface>().tint = color;
                new ColorTile(r).Paint(color, 1);
                return r;
            }

            Color dark = new Color(.009f,.012f,.022f), cyan = new Color(.1f,.88f,1);
            float width = Wall * 2 + .2f;
            Box("Floor", new Vector3(0,-.1f,0), new Vector3(width,.2f,width), new Color(.13f,.18f,.28f));
            Box("Color Run | Eclipse ceiling", new Vector3(0,5,0), new Vector3(width,.2f,width), dark);
            for (int a = 0; a < 360; a += 90)
            {
                Box("Color Run | Obsidian wall", new Vector3(0,2.5f,Wall),new Vector3(width,5,.2f),dark,a);
                foreach (float y in new[]{.14f,4.48f})
                    Box("Rail",new Vector3(0,y,Wall-.12f),new Vector3(width,.04f,.04f),cyan,a);
                foreach (float x in new[]{-.85f,.85f})
                    Box("Neon",new Vector3(x*Wall,2.3f,Wall-.12f),new Vector3(.08f,4.3f,.04f),new Color(.08f,.28f,1),a);
                for (int j = 1; j <= 3; j++)
                    Box("Color Run | Halo LED", new Vector3(0,4.87f,Wall*j/4),new Vector3(Wall*j/2-.26f,.04f,.095f),cyan,a);
            }
            surfaces = new Renderer[Size * Size];
            for (int i=0; i<surfaces.Length; i++)
                surfaces[i] = Box("Tile " + i,new Vector3(i%Size-Center,0,i/Size-Center)*pitch,
                    new Vector3(pitch-.035f,.025f,pitch-.035f),off);
        }

        public void Paint(DynamicColorController board, float warning, float blend)
        {
            if (tiles == null) tiles = System.Array.ConvertAll(surfaces, r => new ColorTile(r));
            for (int i=0; i<tiles.Length; i++)
            {
                Color color = board.Red.Contains(i) ? red : board.Blue.Contains(i) ? blue :
                    board.Green.Contains(i) ? green : off;
                if (warning>0 && board.Next.Contains(i) && !board.Red.Contains(i))
                    color = Color.Lerp(color,Color.black,warning);
                tiles[i].Paint(color,blend);
            }
        }
    }
}
