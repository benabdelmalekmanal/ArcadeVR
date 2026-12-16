using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.PrimitiveType;

namespace ArcadeVR.WhackAMole
{
    public sealed class ArcadeRoom
    {
        public const string Mint="42FFE2", Pink="FF448F", Ink="131333", Plum="40217C", Gold="FFCB38", White="FFF6DF";
        readonly Dictionary<string,Material> paints=new Dictionary<string,Material>();
        readonly List<Mesh> meshes=new List<Mesh>();
        readonly Shader shader;
        public readonly Transform root, hammer;
        public readonly MoleView[] holes=new MoleView[9];

        public static Color Tint(string hex)
        {
            ColorUtility.TryParseHtmlString("#"+hex,out Color c);
            return c;
        }
        public Transform Shape(Transform parent,PrimitiveType type,string hex,float x,float y,float z,float w,float h,float d,bool neon=false)
        {
            var obj=GameObject.CreatePrimitive(type);
            obj.GetComponent<Collider>().enabled=false;
            Object.Destroy(obj.GetComponent<Collider>());
            string key=neon ? hex+"*" : hex;
            if(!paints.TryGetValue(key,out Material m))
            {
                Color c=Tint(hex);
                c.a=neon ? 1 : 0;
                paints[key]=m=new Material(shader){color=c};
            }
            var r=obj.GetComponent<Renderer>();
            r.sharedMaterial=m;
            r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            var t=obj.transform;
            t.SetParent(parent,false);
            t.localPosition=new Vector3(x,y,z);
            t.localScale=new Vector3(w,type==Cylinder ? h*.5f : h,d);
            return t;
        }
        public static Transform Group(Transform parent,string name,Vector3 pos)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false);
            t.localPosition=pos;
            return t;
        }
        // Bake fixed decorative geometry once per paint.
        public void Batch(Transform parent)
        {
            var groups=new Dictionary<Material,List<CombineInstance>>();
            foreach(var f in parent.GetComponentsInChildren<MeshFilter>())
            {
                var m=f.GetComponent<Renderer>().sharedMaterial;
                if(!groups.ContainsKey(m)) groups[m]=new List<CombineInstance>();
                groups[m].Add(new CombineInstance{mesh=f.sharedMesh,transform=parent.worldToLocalMatrix*f.transform.localToWorldMatrix});
                f.gameObject.SetActive(false);
                f.transform.SetParent(root,false);
                Object.Destroy(f.gameObject);
            }
            foreach(var pair in groups)
            {
                var mesh=new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32};
                mesh.CombineMeshes(pair.Value.ToArray());
                meshes.Add(mesh);
                var obj=Group(parent,"Inlay",Vector3.zero).gameObject;
                obj.AddComponent<MeshFilter>().sharedMesh=mesh;
                obj.AddComponent<MeshRenderer>().sharedMaterial=pair.Key;
            }
        }
        public void Dispose()
        {
            foreach(var m in paints.Values) Object.Destroy(m);
            foreach(var m in meshes) Object.Destroy(m);
        }

        public ArcadeRoom(Transform parent,Shader paint)
        {
            shader=paint;
            root=Group(parent,"Midnight arcade",Vector3.zero);
            var set=Group(root,"Cabinet and gallery",Vector3.zero);
            Shape(set,Cube,"10102A",0,-1.24f,0,10,.1f,12,true);
            Shape(set,Cube,Ink,0,3,0,10,.1f,12,true);
            for(int i=-9;i<=9;i++)
            {
                Shape(set,Cube,"333268",i*.5f,-1.18f,0,.009f,.01f,10,true);
                Shape(set,Cube,"333268",0,-1.18f,i*.5f,10,.01f,.009f,true);
            }
            for(int j=0;j<4;j++)
            {
                var wall=Group(set,"Gallery",Vector3.zero);
                wall.localRotation=Quaternion.Euler(0,90*j,0);
                Shape(wall,Cube,"10102A",0,.9f,4,8.1f,4.3f,.1f,true);
                for(int i=-10;i<=10;i++)
                {
                    float x=i*.38f,h=1.1f+.6f*Mathf.Cos(i*2.4f);
                    Shape(wall,Cube,"242056",x,h/2-1,3.86f,.32f,h,.12f);
                    Shape(wall,Cube,i%2==0?Pink:Mint,x,h-1,3.85f,.31f,.025f,.16f,true);
                    Shape(wall,Cube,"6446BD",x,2.3f,3.8f,.03f,1.7f,.04f,true).Rotate(0,0,35);
                }
                foreach(int sign in new[]{-1,1})
                {
                    var cab=Group(wall,"Coin-op",new Vector3(sign*2.48f,0,3));
                    cab.localRotation=Quaternion.Euler(0,sign*24,0);
                    string stripe=sign<0?Pink:Mint;
                    Shape(cab,Cube,Plum,0,0,0,1,2.36f,.68f);
                    Shape(cab,Cube,stripe,0,.86f,-.36f,.92f,.17f,.06f,true);
                    Shape(cab,Cube,Ink,0,.36f,-.36f,.86f,.66f,.05f,true);
                    Shape(cab,Cube,Plum,0,-.08f,-.44f,1,.16f,.46f);
                    Shape(cab,Cylinder,Ink,-.28f,.045f,-.54f,.04f,.14f,.04f);
                    Shape(cab,Sphere,Pink,-.28f,.135f,-.54f,.12f,.12f,.12f);
                    for(int j2=0;j2<3;j2++)
                        Shape(cab,Cylinder,j2==0?Gold:stripe,.05f+.135f*j2,.018f,-.55f,.095f,.04f,.095f,true);
                    Shape(cab,Cube,Ink,0,-.58f,-.36f,.4f,.5f,.04f);
                    Shape(cab,Cube,stripe,0,-.5f,-.39f,.17f,.026f,.04f,true);
                    for(int i=0;i<5;i++)
                        Shape(cab,Cube,stripe,(i-2)*.13f,.43f-.07f*Mathf.Abs(i-2),-.4f,.11f,.11f,.02f,true);
                }
            }
            Shape(set,Cylinder,Plum,0,-.64f,1.19f,1.26f,1.18f,1.28f);
            for(int i=0;i<3;i++)
                Shape(set,Cylinder,i==1?Pink:Mint,0,-.32f-i*.08f,1.19f,1.28f,.025f,1.3f,true);
            foreach(float y in new[]{-.17f,-.115f,-.075f,-.036f})
            {
                string c=y<-.14f?Ink:y<-.1f?Pink:y<-.05f?Mint:"302867";
                Shape(set,Cube,c,0,y,1.19f,1.42f,.07f,1.34f,c==Pink||c==Mint);
                foreach(int sign in new[]{-1,1})
                    Shape(set,Cylinder,c,sign*.71f,y,1.19f,.18f,.07f,1.34f,c==Pink||c==Mint);
            }
            for(int i=0;i<9;i++)
            {
                float x=(i%3-1)*.45f,z=.76f+i/3*.43f;
                foreach(int side in new[]{-1,1})
                    Shape(set,Cube,i%2==0?Pink:Mint,side*.672f,.002f,.63f+i*.14f,.024f,.009f,.092f,true);
                Shape(set,Cylinder,Ink,x,.006f,z,.39f,.016f,.39f);
                Shape(set,Cylinder,Mint,x,.017f,z,.35f,.01f,.35f,true);
                Shape(set,Cylinder,"08091B",x,.024f,z,.32f,.01f,.32f,true);
                holes[i]=new MoleView(this,new Vector3(x,.03f,z),holes[0]);
            }
            Batch(set);
            hammer=Group(root,"Pop mallet",Vector3.zero);
            Shape(hammer,Cylinder,Plum,0,.07f,0,.035f,.3f,.035f);
            for(int i=-2;i<=2;i++)
                Shape(hammer,Cylinder,i==0?Pink:Mathf.Abs(i)==1?Gold:Mint,0,.22f,i*.05f,.152f,.052f,.152f).Rotate(90,0,0);
            Shape(hammer,Sphere,Gold,0,-.08f,0,.055f,.05f,.055f);
            Batch(hammer);
        }
    }
}
