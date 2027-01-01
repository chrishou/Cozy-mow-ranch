using UnityEngine;
using Geometry = CozyMowRanch.RanchMeadow.Geometry;

namespace CozyMowRanch
{
    public partial class RanchV10System
    {
        private Transform _coopTrim, _cafeTrim;

        private void DressBuilding(ref Transform trim,int key,Transform site,bool open)
        {
            if (!open || site==null)
            {
                if (trim!=null) trim.gameObject.SetActive(false);
                return;
            }
            if (trim==null)
            {
                bool cafe=key==CafeArt;
                trim=Own(new GameObject(cafe ? "Harvest kitchen" : "Coop planters").transform);
                Vector3 p=site.position;
                trim.position=new Vector3(p.x,0.04f,p.z);
                if (cafe) trim.localScale=Vector3.one*1.52f;
                if (_farmMeshes[key]==null) _farmMeshes[key]=StarterArt.Porch(cafe);
                AttachStarterArt(trim,_farmMeshes[key]);
            }
            trim.gameObject.SetActive(true);
        }

        private void DressHen(V10AnimalRuntime hen,int index)
        {
            // Retain the existing root, steering, shadows and production state.
            foreach (Renderer r in hen.visual.GetComponentsInChildren<Renderer>())
            {
                if (hen.shadowVisual!=null && r.transform.IsChildOf(hen.shadowVisual)) continue;
                r.enabled=false;
            }
            int variant=index%3;
            int key=HenArt+2*variant;
            var body=new GameObject("Plumage").transform;
            body.SetParent(hen.visual,false);
            Vector3 scale=hen.visual.lossyScale;
            body.localScale=new Vector3(1/scale.x,1/scale.y,1/scale.z);
            hen.henHead=new GameObject("Head").transform;
            hen.henHead.SetParent(body,false);
            hen.henHead.localPosition=new Vector3(0,0.455f,0.148f);
            if (_farmMeshes[key]==null)
            {
                _farmMeshes[key]=StarterArt.Bird(variant,false);
                _farmMeshes[key+1]=StarterArt.Bird(variant,true);
            }
            AttachStarterArt(body,_farmMeshes[key]);
            AttachStarterArt(hen.henHead,_farmMeshes[key+1]);
        }

        private static partial class StarterArt
        {
            // Rounded, shaded lobes share ring vertices. Ellipsoid axes are radii.
            private static void Lobe(Geometry g,Vector3 p,Vector3 size,Color color,int count=8,float tilt=0)
            {
                Quaternion rot=Quaternion.Euler(tilt,0,0);
                int rings=count/2;
                for(int y=0;y<=rings;y++)
                {
                    float latitude=(y/(float)rings-0.5f)*Mathf.PI;
                    int start=g.vertices.Count;
                    for(int i=0;i<count;i++)
                    {
                        Vector3 n=Dir(i*2*Mathf.PI/count)*Mathf.Cos(latitude)+Vector3.up*Mathf.Sin(latitude);
                        float light=0.77f+Vector3.Dot(rot*n,new Vector3(0.18f,0.38f,0.072f));
                        int j=g.Add(p+rot*Vector3.Scale(n,size),color*light);
                        if (y==0) continue;
                        int next=i+1==count ? start : j+1;
                        if (y>1) g.Triangle(j-count,next-count,j);
                        if (y<rings) g.Triangle(j,next-count,next);
                    }
                }
            }

            public static Mesh Bird(int variant,bool head)
            {
                var g=new Geometry();
                Color down=variant==0 ? new Color(1,0.93f,0.75f) : variant==1 ?
                    new Color(0.92f,0.51f,0.18f) : new Color(0.58f,0.68f,0.76f);
                Color beak=new Color(1,0.39f,0.025f);
                if (head)
                {
                    Lobe(g,new Vector3(0,0.023f,0),new Vector3(0.175f,0.174f,0.18f),down,12);
                    Lobe(g,new Vector3(0,-0.006f,0.175f),new Vector3(0.079f,0.046f,0.075f),beak);
                    Lobe(g,new Vector3(0,-0.066f,0.16f),new Vector3(0.041f,0.061f,0.034f),Red);
                    for (int i=-1;i<=1;i++)
                        Lobe(g,new Vector3(0,0.193f-i*i*0.028f,i*0.07f),new Vector3(0.041f,0.078f,0.057f),Red,8,-18);
                    for (int s=-1;s<=1;s+=2)
                    {
                        Lobe(g,new Vector3(s*0.112f,0.04f,0.126f),new Vector3(0.028f,0.04f,0.028f),new Color(0.046f,0.017f,0.009f));
                        Lobe(g,new Vector3(s*0.12f,0.056f,0.147f),Vector3.one*0.011f,Color.white);
                        Lobe(g,new Vector3(s*0.142f,-0.017f,0.092f),new Vector3(0.025f,0.019f,0.035f),new Color(1,0.35f,0.22f));
                    }
                }
                else
                {
                    Lobe(g,new Vector3(0,0.264f,-0.03f),new Vector3(0.231f,0.211f,0.278f),down,12,12);
                    for (int s=-1;s<=1;s+=2)
                    {
                        Lobe(g,new Vector3(s*0.197f,0.27f,-0.04f),new Vector3(0.066f,0.123f,0.174f),Color.Lerp(down,Cream,0.42f),8,17);
                        Lobe(g,new Vector3(s*0.088f,0.043f,0.036f),new Vector3(0.069f,0.043f,0.096f),beak);
                        Lobe(g,new Vector3(s*0.06f,0.38f,-0.242f),new Vector3(0.069f,0.075f,0.166f),down*0.83f,8,38);
                    }
                }
                return g.Finish(head ? "Bright eyes" : "Round hen");
            }

            public static Mesh Duck()
            {
                var g=new Geometry();
                Color yellow=new Color(1,0.73f,0.032f);
                Lobe(g,new Vector3(0,0.10f,0),new Vector3(0.26f,0.18f,0.34f),yellow,12);
                Lobe(g,new Vector3(0,0.32f,0.18f),Vector3.one*0.192f,yellow,12);
                Lobe(g,new Vector3(0,0.29f,0.364f),new Vector3(0.12f,0.048f,0.12f),new Color(1,0.21f,0.012f));
                for(int s=-1;s<=1;s+=2)
                {
                    Lobe(g,new Vector3(0.128f*s,0.35f,0.32f),Vector3.one*0.028f,Iron);
                    Lobe(g,new Vector3(0.23f*s,0.157f,-0.044f),new Vector3(0.062f,0.096f,0.186f),Honey,8,14);
                }
                return g.Finish("Floating duck");
            }

            public static Mesh Porch(bool cafe)
            {
                var g=new Geometry();
                if (cafe)
                {
                    // Deck and scalloped, sage-green lunch counter above the existing wooden table.
                    for(int i=-6;i<=6;i++)
                        Form(g,i*0.31f,0,0,0.298f,2.38f,0.054f,Oak*(0.87f+0.12f*(i%2)));
                    for(int s=-1;s<=1;s+=2)
                    {
                        Form(g,s*1.76f,0.55f,0,0.13f,0.13f,2.98f,Oak);
                        Form(g,s*1.76f,0.55f,0.1f,0.21f,0.21f,0.54f,Pine);
                    }
                    for(int i=0;i<13;i++)
                    {
                        Color cloth=i%2==0 ? Pine : Cream;
                        float x=(i-6)*0.318f;
                        int start=g.vertices.Count;
                        Form(g,x,0,0,0.319f,2.05f,0.10f,cloth);
                        for(int j=start;j<g.vertices.Count;j++)
                        {
                            Vector3 p=g.vertices[j];
                            p.y+=2.88f+p.z*0.19f;
                            g.vertices[j]=p;
                        }
                        Form(g,x,-1,2.54f,0.319f,0.06f,0.18f,cloth);
                        Lobe(g,new Vector3(x,2.55f,-1),new Vector3(0.16f,0.102f,0.046f),cloth);
                    }
                    for(int i=0;i<3;i++)
                    {
                        float x=-0.98f+i*0.5f;
                        Form(g,x,-0.08f,1.01f,0.34f,0.34f,0.10f,Cream,10,1.2f);
                        Lobe(g,new Vector3(x,1.12f,-0.08f),new Vector3(0.17f,0.115f,0.14f),Honey);
                    }
                }
                for(int s=-1;s<=1;s+=2)
                {
                    float x=(cafe ? 1.75f : 1.22f)*s,z=cafe ? -0.75f : -0.82f;
                    Form(g,x,z,0,0.56f,0.51f,0.36f,Bark,8,1.21f);
                    Form(g,x,z,0.28f,0.72f,0.66f,0.07f,Oak,8);
                    for (int i=0;i<6;i++)
                    {
                        Vector3 p=new Vector3(x,0.415f,z)+Dir(i*2.4f)*0.24f;
                        Lobe(g,p,new Vector3(0.164f,0.193f,0.15f),new Color(0.102f,0.42f,0.04f),6);
                        Vector3 bud=p+Vector3.up*(0.17f+i*0.022f);
                        Lobe(g,bud,Vector3.one*0.091f,i%2==0 ? Honey : Red,8);
                        Lobe(g,bud+new Vector3(0,0.069f,-0.044f),Vector3.one*0.045f,Cream,6);
                    }
                }
                return g.Finish(cafe ? "Sage awning" : "Planters");
            }
        }
    }
}
