using UnityEngine;
using static UnityEngine.PrimitiveType;
using static ArcadeVR.WhackAMole.ArcadeRoom;

namespace ArcadeVR.WhackAMole
{
    public sealed class MoleView
    {
        public readonly Transform anchor;
        public readonly SphereCollider sensor;
        readonly Transform body,face,brows,crown;
        readonly Renderer fur;
        readonly Transform[] stars=new Transform[10];
        readonly Material[] coats=new Material[3];
        float burst;
        public MoleView(ArcadeRoom room,Vector3 p,MoleView prototype)
        {
            anchor=Group(room.root,"Burrow",p);
            sensor=anchor.gameObject.AddComponent<SphereCollider>();
            sensor.radius=.153f;
            sensor.center=Vector3.up*.102f;
            sensor.enabled=false;
            if(prototype!=null)
            {
                body=Object.Instantiate(prototype.body,anchor,false);
                face=body.Find("Smile");
                brows=body.Find("Danger");
                crown=body.Find("Jackpot");
                fur=body.Find("Coat").GetComponent<Renderer>();
                coats=prototype.coats;
                AddStars(room);
                return;
            }
            body=Group(anchor,"Pip",Vector3.zero);
            face=Group(body,"Smile",Vector3.zero);
            var colors=new[]{"BE6941",Gold,"FF2548"};
            for(int i=0;i<3;i++)
            {
                var t=room.Shape(body,Sphere,colors[i],0,.105f,0,.265f,.265f,.245f);
                coats[i]=t.GetComponent<Renderer>().sharedMaterial;
                if(i==0) { t.name="Coat"; fur=t.GetComponent<Renderer>(); }
                else { t.SetParent(anchor); Object.Destroy(t.gameObject); }
            }
            brows=Group(body,"Danger",Vector3.zero);
            crown=Group(body,"Jackpot",Vector3.zero);
            foreach(int s in new[]{-1,1})
            {
                room.Shape(face,Sphere,"653451",s*.095f,.182f,0,.067f,.064f,.047f);
                room.Shape(face,Sphere,Pink,s*.095f,.184f,-.018f,.043f,.042f,.022f);
                room.Shape(face,Sphere,Ink,s*.049f,.155f,-.105f,.034f,.046f,.028f);
                room.Shape(face,Sphere,White,s*.049f-.004f,.163f,-.118f,.011f,.013f,.008f,true);
                room.Shape(face,Sphere,Pink,s*.081f,.121f,-.094f,.036f,.018f,.02f);
                room.Shape(face,Sphere,White,s*.027f,.101f,-.117f,.086f,.063f,.048f);
                room.Shape(face,Cube,White,s*.012f,.065f,-.131f,.021f,.029f,.014f);
                room.Shape(face,Sphere,"FFAB86",s*.104f,.039f,-.085f,.072f,.054f,.07f);
                room.Shape(brows,Cube,Ink,s*.052f,.181f,-.102f,.067f,.017f,.018f).Rotate(0,0,s*22);
            }
            room.Shape(face,Sphere,"612442",0,.123f,-.143f,.058f,.039f,.037f);
            room.Shape(crown,Cylinder,"F79017",0,.238f,0,.137f,.037f,.137f);
            for(int i=-1;i<=1;i++)
                room.Shape(crown,Cube,Gold,i*.046f,.26f,-.02f,.035f,.065f,.035f,true).Rotate(0,0,-i*23);
            room.Batch(face);
            body.gameObject.SetActive(false);
            AddStars(room);
        }
        void AddStars(ArcadeRoom room)
        {
            for(int i=0;i<stars.Length;i++)
            {
                stars[i]=room.Shape(anchor,Cube,i%2==0?Gold:White,0,0,0,.018f,.038f,.009f,true);
                stars[i].gameObject.SetActive(false);
            }
        }
        public void Flash(){ burst=.44f; }
        public void Show(Slot slot,float duration,float dt,bool reset)
        {
            if(reset) burst=0;
            sensor.enabled=slot.Active;
            body.gameObject.SetActive(slot.Active);
            if(slot.Active)
            {
                float age=duration-slot.remaining;
                float scale=Mathf.SmoothStep(.08f,1,Mathf.Min(age,slot.remaining)/.105f);
                body.localScale=new Vector3(1,scale*(1+.055f*Mathf.Sin(age*16)),1);
                body.localRotation=Quaternion.Euler(15,8*Mathf.Sin(age*9),6*Mathf.Sin(age*12));
                fur.sharedMaterial=coats[(int)slot.kind];
                brows.gameObject.SetActive(slot.kind==Kind.Red);
                crown.gameObject.SetActive(slot.kind==Kind.Gold);
            }
            burst=Mathf.Max(0,burst-dt);
            for(int i=0;i<stars.Length;i++)
            {
                stars[i].gameObject.SetActive(burst>0);
                if(burst<=0) continue;
                float k=1-burst/.44f,a=i*.62832f;
                stars[i].localPosition=new Vector3(Mathf.Cos(a)*k*.28f,.12f+k*(.86f-k)+Mathf.Sin(a)*k*.19f,-.1f);
                stars[i].localRotation=Quaternion.Euler(0,0,a*57+360*k);
            }
        }
    }
}
