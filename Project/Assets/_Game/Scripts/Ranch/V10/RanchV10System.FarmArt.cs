using UnityEngine;
using Geometry = CozyMowRanch.RanchMeadow.Geometry;

namespace CozyMowRanch
{
    public partial class RanchV10System
    {
        private CozyMeshyPlayerMotion _farmMotion;
        private const int LastTool = (int)FarmAction.Water;
        private const int GrindstoneMesh = LastTool + 5;
        private const int PalletMesh = GrindstoneMesh + 1;
        private const int FruitMesh = PalletMesh + 1;
        private const int CoopArt = FruitMesh+1, CafeArt = CoopArt+1, DuckArt = CafeArt+1, HenArt = DuckArt+1;
        private readonly Mesh[] _farmMeshes = new Mesh[HenArt + 6];
        internal static readonly Vector3 Spout = new Vector3(0,-0.03f,0.45f);

        private void PlayFieldAction(bool water, Vector3 pos, Vector3 direction, bool player)
        {
            var actor = player ? _farmMotion : _rescueNpcMotion;
            if (actor != null && actor.PlayFarmAction(water ? FarmAction.Water : FarmAction.Sow)) return;
            ReleaseFarmBurst(water, pos + Vector3.up*0.68f + direction*0.42f, direction);
        }

        internal void ReleaseFarmBurst(bool water, Vector3 origin, Vector3 direction)
        {
            if (water) SpawnWaterSprayBurst(origin, direction);
            else SpawnSeedTossBurst(origin, direction);
        }

        internal void EquipFarmProp(Transform parent, ref Transform prop, FarmAction action)
        {
            if (action == FarmAction.Sow || action == FarmAction.Feed)
            {
                if (prop != null) prop.gameObject.SetActive(false);
                return;
            }
            int index = (int)action;
            if (_farmMeshes[index] == null) _farmMeshes[index] = StarterArt.Tool(action);
            if (prop == null)
            {
                prop = Own(new GameObject("FarmGrip").transform);
                prop.SetParent(parent,false);
                AttachStarterArt(prop,_farmMeshes[index]);
            }
            else
            {
                prop.GetComponent<MeshFilter>().sharedMesh = _farmMeshes[index];
                prop.gameObject.SetActive(true);
            }
        }

        private void DressRocks(Transform target, int level, int variant)
        {
            int slot = LastTool + Mathf.Clamp(level,1,4);
            if (_farmMeshes[slot] == null) _farmMeshes[slot] = StarterArt.Outcrop(slot-LastTool);
            // Rotate the painted mesh only. The blocking volume stays in tile space.
            Transform rock = new GameObject("Outcrop").transform;
            rock.SetParent(target,false);
            rock.localRotation = Quaternion.Euler(0,variant*137.508f,0);
            AttachStarterArt(rock,_farmMeshes[slot]);
        }

        private static partial class StarterArt
        {
            public static Mesh Outcrop(int level)
            {
                var g = new Geometry();
                var slate = Color.Lerp(new Color(0.67f,0.63f,0.49f),new Color(0.35f,0.40f,0.43f),level*0.22f);
                float scale = 0.78f+level*0.15f;
                RanchMeadow.Cluster(g,Vector3.zero,new Vector3(0.56f,0.56f,0.45f)*scale,slate,level);
                for (int i=0;i<5;i++)
                {
                    float size = i<2 ? 0.36f : 0.16f;
                    Vector3 p = Dir(i*2.4f)*0.63f;
                    RanchMeadow.Cluster(g,p,new Vector3(size,size*1.21f,size*0.85f),slate*(1-i*0.054f),i,6);
                }
                for (int j=0;j<4;j++)
                {
                    Vector3 p = Dir(1.25f+j*1.6f)*0.49f;
                    for (int i=0;i<8;i++)
                    {
                        Vector3 ray = Dir(i*2.4f+j);
                        Vector3 side = Vector3.Cross(ray,Vector3.up)*0.097f;
                        Vector3 tip = p+ray*(0.23f+i*0.024f)+Vector3.up*(0.3f+0.10f*(i%4));
                        Vector3 mid = (p+tip)*0.50f+Vector3.up*0.11f;
                        Color leaf = i%2==0 ? new Color(0.23f,0.55f,0.036f) : new Color(0.085f,0.42f,0.065f);
                        int k = g.Add(p,Pine*0.49f);
                        g.Add(mid-side,leaf*0.65f,0.016f);
                        g.Add(tip,new Color(0.64f,0.85f,0.09f),0.047f);
                        g.Add(mid+side,leaf,0.016f);
                        g.Quad(k);
                    }
                }
                return g.Finish("Overgrown slate " + level);
            }

            public static Mesh Fruit()
            {
                var g = new Geometry();
                Form(g,0,0,-0.39f,0.58f,0.58f,0.24f,Red,10,1.70f);
                Form(g,0,0,-0.15f,0.99f,0.99f,0.33f,Red,10,0.98f);
                Form(g,0,0,0.18f,0.97f,0.97f,0.16f,Red,10,0.62f);
                for (int i=0;i<5;i++)
                {
                    int k = g.Add(Vector3.up*0.41f,Pine);
                    g.Add(Dir(i*1.257f-0.53f)*0.12f+Vector3.up*0.35f,Pine);
                    g.Add(Dir(i*1.257f)*0.36f+Vector3.up*0.33f,new Color(0.27f,0.66f,0.04f));
                    g.Add(Dir(i*1.257f+0.53f)*0.12f+Vector3.up*0.35f,Pine);
                    g.Quad(k);
                }
                Form(g,0,0,0.34f,0.09f,0.09f,0.15f,Pine,5);
                return g.Finish("Sun-warmed tomato");
            }

            public static Mesh Pallet()
            {
                var g = new Geometry();
                for (int i=0;i<7;i++)
                    Form(g,(i-3)*0.212f,0,0,0.20f,1.34f,0.12f,Oak*(1+0.058f*i));
                for (int side=-1;side<=1;side+=2)
                {
                    Form(g,0,side*0.62f,0.12f,1.48f,0.084f,0.097f,Bark);
                    for (int end=-1;end<=1;end+=2)
                    {
                        Form(g,end*0.72f,side*0.62f,0.025f,0.14f,0.14f,0.36f,Oak);
                        Form(g,end*0.72f,side*0.62f,0.32f,0.15f,0.15f,0.05f,Iron);
                        Form(g,end*0.72f,side*0.62f,0.37f,0.135f,0.135f,0.042f,Honey);
                    }
                }
                return g.Finish("Tomato receiving pallet");
            }

            public static Mesh Grinder()
            {
                var g = new Geometry();
                StationRing(g,-1.35f);
                for (int i=0;i<8;i++)
                    Form(g,-1.55f+i*0.30f,0.20f,0,0.28f,1.24f,0.086f,Oak);
                for (int i=0;i<4;i++)
                    Form(g,-0.95f+(i%2-0.5f)*0.84f,0.18f+(i/2-0.5f)*0.46f,0.08f,
                        0.13f,0.13f,0.62f,Bark);
                Form(g,-0.95f,0.18f,0.61f,1.21f,0.72f,0.12f,Oak);
                Form(g,-0.95f,0.18f,0.72f,1.25f,0.77f,0.045f,Honey);
                Vector3 hub = new Vector3(-0.92f,1.02f,0.24f);
                Rod(g,hub+Vector3.forward*0.11f,hub-Vector3.forward*0.11f,0.82f,0.82f,Iron);
                Rod(g,hub+Vector3.forward*0.1f,hub-Vector3.forward*0.12f,0.76f,0.76f,new Color(0.39f,0.44f,0.47f));
                Rod(g,hub,hub-Vector3.forward*0.21f,0.25f,0.25f,Honey);
                Rod(g,hub,hub-Vector3.forward*0.27f,0.09f,0.09f,Iron);
                for (int side=-1;side<=1;side+=2)
                {
                    float x = side*1.24f-0.34f;
                    Form(g,x,0.59f,0,0.12f,0.12f,1.71f,Oak);
                    Form(g,x,0.59f,1.68f,0.16f,0.16f,0.09f,Honey);
                }
                for (int i=0;i<9;i++)
                {
                    Color cloth = i%2==0 ? Pine : Cream;
                    Form(g,-1.54f+i*0.30f,0.51f,1.56f,0.30f,0.93f,0.085f,cloth);
                    Form(g,-1.54f+i*0.30f,0.09f,1.42f,0.30f,0.09f,0.16f,cloth);
                }
                return g.Finish("Copper and cedar grindstone");
            }

            // A tapered shaft with its own local axis. Grip origin stays on the palm.
            private static void Rod(Geometry g, Vector3 a, Vector3 b, float w, float endWidth, Color color)
            {
                int start = g.vertices.Count;
                Form(g,0,0,0,w,w,(b-a).magnitude,color,8,endWidth/w);
                Quaternion rot = Quaternion.FromToRotation(Vector3.up,b-a);
                for (int i=start;i<g.vertices.Count;i++) g.vertices[i] = a + rot*g.vertices[i];
            }

            public static Mesh Tool(FarmAction action)
            {
                var g = new Geometry();
                Color steel = new Color(0.46f,0.70f,0.82f);
                if (action == FarmAction.Water)
                {
                    Color enamel = new Color(0.044f,0.62f,0.62f);
                    Form(g,0,0,-0.34f,0.34f,0.34f,0.27f,enamel,14,0.90f);
                    Form(g,0,0,-0.35f,0.36f,0.36f,0.03f,Pine,14);
                    Form(g,0,0,-0.088f,0.33f,0.33f,0.024f,Honey,14);
                    Form(g,0,0,-0.063f,0.20f,0.20f,0.005f,Iron,12);
                    for (int side=-1;side<=1;side+=2)
                        Rod(g,new Vector3(0,-0.08f,side*0.13f),new Vector3(0,0,side*0.09f),0.03f,0.03f,Pine);
                    Rod(g,Vector3.back*0.1f,Vector3.forward*0.1f,0.045f,0.045f,Oak);
                    Rod(g,new Vector3(0,-0.28f,0.08f),Spout,0.13f,0.048f,enamel);
                    Rod(g,Spout-new Vector3(0,0.04f,0.06f),Spout,0.045f,0.13f,Honey);
                }
                else
                {
                    bool sickle = action == FarmAction.Reap;
                    float len = sickle ? 0.54f : 0.59f;
                    Rod(g,Vector3.back*0.11f,Vector3.forward*len,0.058f,0.044f,Oak);
                    Rod(g,Vector3.back*0.13f,Vector3.back*0.08f,0.078f,0.069f,Honey);
                    Rod(g,Vector3.forward*(len-0.13f),Vector3.forward*len,0.078f,0.087f,Iron);
                    Rod(g,Vector3.forward*(len-0.14f),Vector3.forward*(len-0.10f),0.074f,0.074f,Honey);
                    if (action == FarmAction.Axe)
                    {
                        Form(g,0,len-0.055f,-0.14f,0.095f,0.27f,0.22f,steel,4,0.54f);
                        Form(g,0,len-0.055f,-0.17f,0.038f,0.30f,0.04f,Color.white,4,0.91f);
                    }
                    else
                    {
                        // Crescent with a bright bevel on the inside of the blade.
                        for (int i=0; i<=12; i++)
                        {
                            float u = i/12f, rad = u*2.70f;
                            Vector3 p = sickle ? new Vector3(0.21f*(Mathf.Cos(rad)-1),0,len+0.21f*Mathf.Sin(rad)-0.04f)
                                : new Vector3(0,0.29f-0.58f*u,len-0.10f*Mathf.Pow(2*u-1,2));
                            Vector3 across = sickle ? new Vector3(-Mathf.Cos(rad),0,-Mathf.Sin(rad)) :
                                new Vector3(0.23f,0,-1);
                            float width = sickle ? 0.10f*(1-u*u) : 0.09f*Mathf.Sin(Mathf.PI*u);
                            if (sickle)
                            {
                                // Keep the crescent almost parallel to the ground when the shaft tilts.
                                Quaternion bevel = Quaternion.Euler(-32,0,0);
                                Vector3 neck = Vector3.forward*(len-0.04f);
                                p = neck + bevel*(p-neck);
                                across = bevel*across;
                            }
                            int j = g.Add(p,Iron);
                            g.Add(p+across*width*0.69f,steel);
                            g.Add(p+across*width,Color.white);
                            if (i==0) continue;
                            for (int k=j;k<j+2;k++)
                            {
                                g.Triangle(k-3,k-2,k);
                                g.Triangle(k,k-2,k+1);
                            }
                        }
                    }
                }
                return g.Finish("Farm " + action);
            }
        }
    }
}
