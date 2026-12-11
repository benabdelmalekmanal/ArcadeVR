using System;
using System.Collections.Generic;
using UnityEngine;

namespace ArcadeVR.Fruit
{
    internal sealed class FruitAppearance
    {
        enum Kind { Apple, Orange, Melon, Pineapple, Kiwi, Banana, Strawberry }

        readonly Mesh top;
        readonly Mesh bottom;
        readonly Material skin;
        readonly Material flesh;
        readonly Material leaf;
        readonly Material stem;
        readonly Kind kind;
        readonly Vector3 axes;

        internal string Name { get; }
        internal Color Juice { get; }
        internal float Radius => Mathf.Max(axes.x, axes.y);

        internal static FruitAppearance[] Create(List<UnityEngine.Object> assets)
        {
            var leaf = Lit("Feuille", new Color(.23f, .42f, .11f), .35f, assets);
            var stem = Lit("Pédoncule", new Color(.32f, .16f, .064f), .22f, assets);
            return new[]
            {
                new FruitAppearance(Kind.Apple, "Pomme rouge", new Vector3(.115f, .104f, .115f), new Color(1f, .22f, .13f), leaf, stem, assets),
                new FruitAppearance(Kind.Orange, "Orange", new Vector3(.105f, .102f, .105f), new Color(1f, .57f, .09f), leaf, stem, assets),
                new FruitAppearance(Kind.Melon, "Pastèque", new Vector3(.136f, .159f, .136f), new Color(1f, .24f, .36f), leaf, stem, assets),
                new FruitAppearance(Kind.Pineapple, "Ananas", new Vector3(.105f, .138f, .105f), new Color(1f, .75f, .22f), leaf, stem, assets),
                new FruitAppearance(Kind.Kiwi, "Kiwi", new Vector3(.088f, .112f, .088f), new Color(.65f, .90f, .24f), leaf, stem, assets),
                new FruitAppearance(Kind.Banana, "Banane", new Vector3(.046f, .166f, .051f), new Color(1f, .88f, .37f), leaf, stem, assets),
                new FruitAppearance(Kind.Strawberry, "Fraise", new Vector3(.096f, .115f, .096f), new Color(1f, .16f, .32f), leaf, stem, assets)
            };
        }

        FruitAppearance(Kind kind, string name, Vector3 axes, Color juice, Material leaf, Material stem, List<UnityEngine.Object> assets)
        {
            this.kind = kind;
            this.axes = axes;
            this.leaf = leaf;
            this.stem = stem;
            Name = name;
            Juice = juice;
            skin = Lit(name + " — peau", Color.white,
                kind == Kind.Kiwi ? .24f : kind == Kind.Orange || kind == Kind.Pineapple ? .42f : .56f, assets);
            flesh = Lit(name + " — chair", Color.white, .51f, assets);
            skin.SetTexture("_BaseMap", Texture(name + " — peau", SkinPixel, 192, true, assets));
            flesh.SetTexture("_BaseMap", Texture(name + " — coupe", FleshPixel, 128, false, assets));
            top = MakeMesh(true, assets);
            bottom = MakeMesh(false, assets);
        }

        internal Transform MakeHalf(Transform parent, bool upper)
        {
            var half = new GameObject(upper ? "Moitié supérieure" : "Moitié inférieure");
            half.transform.SetParent(parent, false);
            half.AddComponent<MeshFilter>().sharedMesh = upper ? top : bottom;
            half.AddComponent<MeshRenderer>().sharedMaterials = new[] { skin, flesh };
            if (upper && (kind == Kind.Apple || kind == Kind.Orange))
            {
                AddDetail(half.transform, stem, "Tige", new Vector3(0, axes.y + .006f, 0),
                    new Vector3(.012f, .033f, .012f), Quaternion.Euler(0f, 0f, -16f));
                AddDetail(half.transform, leaf, "Feuille", new Vector3(.027f, axes.y + .012f, 0),
                    new Vector3(.061f, .007f, .027f), Quaternion.Euler(16f, -32f, 21f));
            }
            else if (upper && (kind == Kind.Pineapple || kind == Kind.Strawberry))
            {
                bool crown = kind == Kind.Pineapple;
                for (int i = 0; i < 6; i++)
                {
                    float angle = i * Mathf.PI / 3f;
                    var offset = new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle));
                    var direction = (offset * (crown ? .53f : 1f) + Vector3.up * (crown ? 1f : .22f)).normalized;
                    AddDetail(half.transform, leaf, "Feuille", Vector3.up * (axes.y - .006f) +
                        direction * (crown ? .044f : .032f), new Vector3(.019f, crown ? .114f : .068f, .009f),
                        Quaternion.FromToRotation(Vector3.up, direction));
                }
            }
            return half.transform;
        }

        static void AddDetail(Transform parent, Material material, string name, Vector3 at, Vector3 size, Quaternion rotation)
        {
            var detail = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            detail.name = name;
            detail.transform.SetParent(parent, false);
            detail.transform.localPosition = at;
            detail.transform.localScale = size;
            detail.transform.localRotation = rotation;
            UnityEngine.Object.Destroy(detail.GetComponent<Collider>());
            detail.GetComponent<MeshRenderer>().sharedMaterial = material;
        }

        Mesh MakeMesh(bool upper, List<UnityEngine.Object> assets)
        {
            const int sectors = 32;
            const int rings = 12;
            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            var skinTriangles = new List<int>();
            var fleshTriangles = new List<int>();
            for (int row = 0; row <= rings; row++)
            {
                float v = (row / (float)rings + (upper ? 1f : 0f)) * .5f;
                float t = (v - .5f) * Mathf.PI;
                for (int side = 0; side <= sectors; side++)
                {
                    float u = side / (float)sectors;
                    float a = u * Mathf.PI * 2f;
                    vertices.Add(Surface(a, t));
                    uv.Add(new Vector2(u, v));
                    if (row == rings || side == sectors)
                        continue;
                    int k = row * (sectors + 1) + side;
                    skinTriangles.AddRange(new[] { k, k + sectors + 1, k + sectors + 2, k, k + sectors + 2, k + 1 });
                }
            }

            int center = vertices.Count;
            vertices.Add(Vector3.zero);
            uv.Add(Vector2.one * .5f);
            for (int i = 0; i <= sectors; i++)
            {
                float a = i / (float)sectors * Mathf.PI * 2f;
                var edge = Surface(a, 0f);
                vertices.Add(edge);
                uv.Add(new Vector2(.5f + edge.x / (axes.x * 2.03f), .5f + edge.z / (axes.z * 2.03f)));
                if (i == sectors)
                    continue;
                fleshTriangles.AddRange(upper
                    ? new[] { center, center + i + 1, center + i + 2 }
                    : new[] { center, center + i + 2, center + i + 1 });
            }

            var mesh = new Mesh { name = Name + (upper ? " haute" : " basse") };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = 2;
            mesh.SetTriangles(skinTriangles, 0);
            mesh.SetTriangles(fleshTriangles, 1);
            mesh.RecalculateNormals();
            var normals = mesh.normals;
            for (int row = 0; row <= rings; row++)
            {
                int seam = row * (sectors + 1);
                Vector3 mean = (normals[seam] + normals[seam + sectors]).normalized;
                normals[seam] = mean;
                normals[seam + sectors] = mean;
            }
            mesh.normals = normals;
            mesh.RecalculateBounds();
            assets.Add(mesh);
            return mesh;
        }

        Vector3 Surface(float angle, float latitude)
        {
            float vertical = Mathf.Sin(latitude);
            float width = Mathf.Cos(latitude);
            float lobes = Mathf.Cos(angle * 5f);
            float bend = 0f;
            if (kind == Kind.Apple)
            {
                width = Mathf.Pow(Mathf.Max(0f, width), .78f) * (1f + vertical * .12f + lobes * .035f);
                vertical *= 1f - .10f * Mathf.Pow(Mathf.Abs(vertical), 12f);
            }
            else if (kind == Kind.Pineapple)
            {
                width = Mathf.Pow(Mathf.Max(0f, width), .52f) * (1f + .023f * Mathf.Sin(angle * 12f + latitude * 16f));
            }
            else if (kind == Kind.Strawberry)
            {
                width *= 1f + .52f * vertical;
            }
            else if (kind == Kind.Banana)
            {
                bend = .09f * vertical * vertical;
                width *= 1f + .10f * lobes;
            }
            return Vector3.Scale(axes, new Vector3(Mathf.Cos(angle) * width, vertical, Mathf.Sin(angle) * width))
                + Vector3.right * bend;
        }

        Color SkinPixel(float u, float v)
        {
            float angle = u * Mathf.PI * 2f;
            float x = Mathf.Cos(angle);
            float z = Mathf.Sin(angle);
            float clouds = Mathf.PerlinNoise(x * 3f + 7f + v, z * 3f + 5f + v * 5f);
            float pores = Mathf.PerlinNoise(x * 81f + v * 61f + 90f, z * 81f + 110f);
            if (kind == Kind.Pineapple)
            {
                float seam = Mathf.Max(Mathf.Abs(Mathf.Sin(angle * 7f + v * 31f)), Mathf.Abs(Mathf.Sin(angle * 7f - v * 31f)));
                return Color.Lerp(new Color(.73f, .46f, .14f), new Color(.29f, .20f, .062f),
                    Mathf.SmoothStep(0f, 1f, (seam - .82f) * 5.3f)) * (.88f + pores * .25f);
            }
            if (kind == Kind.Kiwi)
                return Color.Lerp(new Color(.32f, .20f, .09f), new Color(.61f, .43f, .23f), clouds) * (.72f + pores * .45f);
            if (kind == Kind.Banana)
            {
                var yellow = Color.Lerp(new Color(.88f, .69f, .11f), new Color(1f, .90f, .30f), clouds);
                float darkTip = Mathf.Pow(Mathf.Abs(v * 2f - 1f), 22f);
                return Color.Lerp(yellow, new Color(.33f, .23f, .077f), darkTip) * (.88f + pores * .23f);
            }
            if (kind == Kind.Strawberry)
            {
                float seed = Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 13f + Mathf.Floor(v * 30f) * 1.4f)), 20f)
                    * Mathf.Pow(Mathf.Abs(Mathf.Sin(v * 30f * Mathf.PI)), 13f);
                return Color.Lerp(Color.Lerp(new Color(.65f, .024f, .06f), new Color(1f, .22f, .27f), clouds),
                    new Color(1f, .82f, .42f), seed * .88f) * (.89f + pores * .16f);
            }
            if (kind == Kind.Melon)
            {
                float ripple = Mathf.Sin(angle * 9f + Mathf.Sin(v * 22f) * .48f + clouds * 1.2f);
                return Color.Lerp(new Color(.045f, .22f, .07f), new Color(.33f, .58f, .14f),
                    Mathf.SmoothStep(0f, 1f, (ripple + .43f) * .93f)) * (.84f + pores * .28f);
            }
            if (kind == Kind.Orange)
                return Color.Lerp(new Color(.82f, .27f, .017f), new Color(1f, .63f, .10f), clouds) * (.84f + pores * .26f);
            float blush = Mathf.Clamp01(clouds * 1.13f + .17f * Mathf.Sin(angle * 15f + v * 9f));
            return Color.Lerp(new Color(.50f, .035f, .019f), new Color(.99f, .37f, .10f), blush) * (.88f + pores * .18f);
        }

        Color FleshPixel(float u, float v)
        {
            var p = new Vector2(u - .5f, v - .5f) * 2f;
            float r = p.magnitude;
            float angle = Mathf.Atan2(p.y, p.x);
            float grain = Mathf.PerlinNoise(u * 56f, v * 56f);
            if (kind == Kind.Kiwi)
            {
                float stripe = Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 16f)), 12f);
                if (stripe > .68f && Mathf.Abs(r - .56f) < .037f)
                    return new Color(.12f, .11f, .062f);
                return Color.Lerp(new Color(.86f, .94f, .53f), new Color(.42f, .64f, .15f),
                    Mathf.SmoothStep(0f, 1f, (r - .16f) * 1.36f)) * (.91f + grain * .15f + stripe * .052f);
            }
            if (kind == Kind.Pineapple)
                return Color.Lerp(new Color(1f, .91f, .48f), new Color(.95f, .69f, .19f), r * .82f) * (.90f + grain * .16f);
            if (kind == Kind.Banana)
                return Color.Lerp(new Color(.96f, .90f, .65f), new Color(.88f, .70f, .23f),
                    Mathf.SmoothStep(0f, 1f, (r - .84f) * 6f)) * (.91f + grain * .15f);
            if (kind == Kind.Strawberry)
                return Color.Lerp(new Color(1f, .72f, .69f), new Color(.84f, .08f, .17f),
                    Mathf.SmoothStep(0f, 1f, r)) * (.92f + grain * .12f);
            if (kind == Kind.Orange)
            {
                float membrane = Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 5f)), 22f);
                return Color.Lerp(new Color(1f, .47f + grain * .18f, .062f), new Color(1f, .83f, .43f),
                    Mathf.Max(membrane * .75f, Mathf.SmoothStep(0f, 1f, (r - .83f) * 10f)));
            }
            if (kind == Kind.Melon)
            {
                float seed = Mathf.Abs(Mathf.Sin(angle * 8f + r * 15f));
                if (seed < .10f && (Mathf.Abs(r - .48f) < .023f || Mathf.Abs(r - .69f) < .027f))
                    return new Color(.18f, .078f, .039f);
                return Color.Lerp(new Color(.91f, .17f + grain * .18f, .27f), new Color(.71f, .80f, .34f),
                    Mathf.SmoothStep(0f, 1f, (r - .81f) * 8f));
            }
            if (Mathf.Abs(Mathf.Sin(angle * 2.5f)) < .24f && Mathf.Abs(r - .19f) < .046f)
                return new Color(.28f, .13f, .056f);
            return Color.Lerp(new Color(.98f, .88f, .65f) * (.92f + grain * .10f), new Color(.75f, .21f, .10f),
                Mathf.SmoothStep(0f, 1f, (r - .93f) * 18f));
        }

        static Texture2D Texture(string name, Func<float, float, Color> sample, int size, bool repeat, List<UnityEngine.Object> assets)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGB24, true)
            {
                name = name,
                wrapModeU = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp,
                wrapModeV = TextureWrapMode.Clamp,
                anisoLevel = 2
            };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                pixels[y * size + x] = sample(x / (size - 1f), y / (size - 1f));
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            assets.Add(texture);
            return texture;
        }

        static Material Lit(string name, Color color, float smoothness, List<UnityEngine.Object> assets)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", smoothness);
            assets.Add(material);
            return material;
        }
    }
}
