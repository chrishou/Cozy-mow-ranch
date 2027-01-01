using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyMowRanch
{
    internal sealed partial class RanchMeadow
    {
        private Mesh waterMesh, shoreMesh, cloudSheet, shoal;
        private readonly List<Renderer> shoalRoots = new List<Renderer>();
        private uint waterIndices;
        // Four stretches of river and three ponds can be culled independently by the camera.
        private readonly Mesh[] fringes=new Mesh[7], willows=new Mesh[7];
        private static int Reach(float x) => x < -23 ? 0 : x < 0 ? 1 : x < 23 ? 2 : 3;
        private Material waterPaint, mirror, vapor;
        private Texture2D sky, oldBed;
        private Renderer oldCreek, oldBanks;
        private GameObject pondBounds;
        private readonly Mesh[] pondHull = new Mesh[3];
        private readonly List<MeshFilter> crossings = new List<MeshFilter>();
        private const float Sea = 0.09f;

        // Same centreline as the authored CreekCol segments. Pinch only the two bridge mouths.
        internal static float Channel(float x)
        {
            float d=(x+1.8f)/5.2f;
            return -1.15f*Mathf.Exp(-d*d)*(1-SCurve(6.5f,10.5f,Mathf.Abs(x)))
                +11.4f*SCurve(-13,-47,x)+0.85f*Mathf.Sin((x+13)*0.24f)*SCurve(-13,-24,x)
                +2.35f*SCurve(13,45,x)-0.45f*Mathf.Sin((x-13)*0.20f)*SCurve(13,26,x);
        }

        private static float SCurve(float lo,float hi,float t) =>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(lo,hi,t));

        private static Vector3 WaterEdge(float x,int side)
        {
            float d=(x+0.5f)/5.4f;
            float width=2.45f+0.72f*Mathf.Exp(-d*d)*(1-SCurve(7,10.6f,Mathf.Abs(x)))
                +1.95f*SCurve(14,42,x)-0.32f*SCurve(-28,-44,x);
            float variation=0.16f*Mathf.Sin(1.27f*x+side)+0.10f*Mathf.Sin(2.87f*x+side*3);
            float extent=Mathf.Lerp(2.05f,width+variation,SCurve(1,3,Mathf.Abs(Mathf.Abs(x)-11)));
            return new Vector3(x,Sea,Channel(x)+side*extent);
        }

        private void BuildWaterside()
        {
            oldCreek=GameObject.Find("Creek_Water")?.GetComponentInChildren<MeshRenderer>();
            if (oldCreek==null) return;
            oldBanks=GameObject.Find("Creek_Banks")?.GetComponentInChildren<MeshRenderer>();
            waterPaint=oldCreek.sharedMaterial;
            oldCreek.enabled=false;
            if (oldBanks!=null) oldBanks.enabled=false;

            mirror=new Material(Resources.Load<Shader>("Materials/FarmReflection")) { hideFlags=HideFlags.DontSave };
            vapor=new Material(Resources.Load<Shader>("Materials/FarmClouds")) { hideFlags=HideFlags.DontSave };
            var plane=new Geometry();
            foreach (Vector3 corner in new[]{new Vector3(-78,8.4f,-78),new Vector3(78,8.4f,-78),
                new Vector3(78,8.4f,78),new Vector3(-78,8.4f,78)}) plane.Add(corner,Color.white);
            plane.Quad(0);
            cloudSheet=plane.Finish("Cloud ceiling");
            sky=PaintSky();
            Shader.SetGlobalTexture("_RanchSky",sky);
            // The backing plane stretches a 96m painting across 136m. Mask its legacy bank
            // in texture space, independently of the collision-aligned waterline.
            oldBed=new Texture2D(256,1,TextureFormat.RGBA32,false,true)
                { name="Painted river mask",wrapMode=TextureWrapMode.Clamp,hideFlags=HideFlags.DontSave };
            for (int i=0;i<256;i++)
            {
                float x=((i+0.5f)/256-0.5f)*96;
                float d=(x+0.5f)/5.4f;
                float radius=2.45f+0.72f*Mathf.Exp(-d*d)+1.95f*SCurve(14,42,x)-0.32f*SCurve(-28,-44,x);
                oldBed.SetPixel(i,0,new Color((Channel(x)*1.42f+5)/28,radius*1.42f/9,0));
            }
            oldBed.Apply(false,true);
            Shader.SetGlobalTexture("_RanchShore",oldBed);
            var surface=new Geometry();
            var banks=new Geometry[fringes.Length];
            var trees=new Geometry[fringes.Length];
            for(int i=0;i<banks.Length;i++)
            {
                banks[i]=new Geometry();
                trees[i]=new Geometry();
            }
            var border=new Geometry();
            for (int i=0;i<=260;i++)
            {
                float x=-65+i*0.5f;
                Vector3 south=WaterEdge(x,-1),north=WaterEdge(x,1);
                for (int band=0;band<=4;band++)
                {
                    float f=band*0.25f;
                    int j=surface.Add(Vector3.Lerp(south,north,f),Color.white,x+68,f);
                    if (i>0 && band>0) Stitch(surface,j,5);
                }
                for(int side=-1;side<=1;side+=2)
                {
                    Vector3 edge=side<0 ? south : north;
                    Margin(border,edge,Vector3.forward*side,8,i>0);
                    if (Mathf.Abs(Mathf.Abs(x)-11)<2) continue;
                    if (i%3==0)
                    {
                        for(int k=0;k<5;k++)
                        {
                            Vector3 p=edge + new Vector3(Range(-0.38f,0.38f),0.02f,side*Range(0.36f,0.62f));
                            Leaf(banks[Reach(x)],p,Dir(k*2.4f)*0.21f+Vector3.up*Range(0.11f,0.28f),0.052f,new Color(0.19f,0.47f,0.044f));
                        }
                    }
                    if (i%6!=1 || (side>0 && i%12==1)) continue;
                    Fringe(banks[Reach(x)],edge,Vector3.forward*side,i+side);
                }
            }
            // The fishing plot has clearable scenery inside the bend. Its foundation
            // follows the obstacle renderer instead of permanently narrowing the channel.
            var shelf=new Geometry();
            Cluster(shelf,Vector3.zero,new Vector3(1.13f,0.20f,1.03f),new Color(0.38f,0.31f,0.19f),0,10);
            Cluster(shelf,Vector3.up*0.055f,new Vector3(0.95f,0.17f,0.88f),new Color(0.16f,0.42f,0.066f),0.32f,10);
            for(int i=0;i<6;i++)
            {
                Vector3 p=Dir(i*1.045f)*0.84f;
                Cluster(shelf,p,new Vector3(0.26f,0.24f,0.20f),new Color(0.42f,0.43f,0.34f),i,5);
                for (int k=0;k<5;k++)
                    Leaf(shelf,p+Vector3.up*0.11f,Dir(k+i)*0.23f+Vector3.up*(0.21f+k*0.046f),0.055f,
                        new Color(0.22f,0.52f,0.086f));
            }
            shoal=shelf.Finish("Temporary cove ledge");
            foreach (var tf in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                if ((tf.name=="Bridge_Left" || tf.name=="Bridge_Right") && tf.sharedMesh!=null)
                    crossings.Add(tf);
            }
            pondBounds=new GameObject("Lily ponds");
            pondBounds.hideFlags=HideFlags.DontSave;
            Pond(surface,border,banks[4],trees[4],new Vector3(-25.8f,Sea,-35.6f),4.7f,3.15f,0);
            Pond(surface,border,banks[5],trees[5],new Vector3(5.2f,Sea,-27.6f),2.64f,1.75f,1);
            Pond(surface,border,banks[6],trees[6],new Vector3(35f,Sea,26.5f),5.1f,3.4f,2);
            foreach(float x in new[]{-37f,-28f,-14.6f,-6.7f,7.4f,16.5f,25f,38.6f})
                Willow(trees[Reach(x)],WaterEdge(x,1)+Vector3.forward*0.62f,Range(0.79f,1.13f));
            waterMesh=surface.Finish("Creek and ponds");
            shoreMesh=border.Finish("Wet margins");
            waterIndices=waterMesh.GetIndexCount(0)+shoreMesh.GetIndexCount(0)+cloudSheet.GetIndexCount(0);
            for(int i=0;i<banks.Length;i++)
            {
                fringes[i]=banks[i].Finish("Reeds "+i);
                willows[i]=trees[i].Finish("Willows "+i);
                Bounds bounds=willows[i].bounds;
                bounds.Expand(new Vector3(5,6,8)); // include the reflected canopy
                willows[i].bounds=bounds;
                waterIndices+=fringes[i].GetIndexCount(0)+2*willows[i].GetIndexCount(0);
                fringes[i].UploadMeshData(true);
                willows[i].UploadMeshData(true);
            }
        }

        private static void Stitch(Geometry g,int j,int stride)
        {
            g.Triangle(j-stride-1,j-stride,j);
            g.Triangle(j-stride-1,j,j-1);
        }

        private void Margin(Geometry g,Vector3 p,Vector3 normal,int stride,bool join)
        {
            float w=0.57f+0.11f*Mathf.Sin(p.x*3+p.z*2);
            int j=g.Add(p-normal*0.065f-Vector3.up*0.034f,new Color(0.095f,0.19f,0.115f));
            g.Add(p+normal*0.10f+Vector3.up*0.055f,new Color(0.61f,0.39f,0.19f));
            g.Add(p+normal*(w*0.68f)+Vector3.up*0.066f,new Color(0.32f,0.49f,0.084f));
            g.Add(p+normal*w-Vector3.up*0.08f,new Color(0.18f,0.40f,0.08f));
            if (join) for (int n=1;n<4;n++) Stitch(g,j+n,stride);
        }

        private void Pond(Geometry water,Geometry border,Geometry bank,Geometry trees,Vector3 center,float rx,float rz,int seed)
        {
            Vector3 Rim(float rad)
            {
                float swell=1+0.10f*Mathf.Sin(3*rad+seed)+0.052f*Mathf.Cos(5*rad+seed);
                return new Vector3(Mathf.Cos(rad)*rx,0,Mathf.Sin(rad)*rz)*swell;
            }
            for(int i=0;i<=64;i++)
            {
                float a=i*Mathf.PI/32;
                Vector3 offset=Rim(a);
                for(int n=0;n<=4;n++)
                {
                    int k=water.Add(center+offset*(n*0.25f),Color.white,-1,0.5f-n*0.125f);
                    if (n>0 && i>0) Stitch(water,k,5);
                }
                Margin(border,center+offset,Dir(a),4,i>0);
                if (i%(seed==1 ? 10 : 7)==1) Fringe(bank,center+offset,Dir(a),seed+i);
            }
            Willow(trees,center+Rim(2.22f)+Vector3.forward*0.20f,rx*0.26f);
            // Give the character controller a vertical wall, not a climbable rounded surface.
            var blocker=new GameObject("Pond_"+seed);
            blocker.transform.SetParent(pondBounds.transform,false);
            blocker.transform.position=center;
            var hull=new Geometry();
            for(int i=0;i<=24;i++)
            {
                Vector3 rim=Rim(i*Mathf.PI/12)*0.91f;
                int j=hull.Add(rim-Vector3.up*0.3f,Color.white);
                hull.Add(rim+Vector3.up*2.6f,Color.white);
                if (i>0) Stitch(hull,j+1,2);
            }
            pondHull[seed]=hull.Finish("Deep water "+seed);
            var col=blocker.AddComponent<MeshCollider>();
            col.convex=true;
            col.sharedMesh=pondHull[seed];
        }

        private void Fringe(Geometry g,Vector3 p,Vector3 outwards,int seed)
        {
            Vector3 side=Vector3.Cross(outwards,Vector3.up);
            for (int i=0;i<4;i++)
            {
                float r=Range(0.09f,0.35f);
                Vector3 at=p+side*Range(-0.84f,0.84f)+outwards*Range(-0.13f,0.43f);
                Cluster(g,at-Vector3.up*0.046f,new Vector3(1.29f,0.93f,0.92f)*r,
                    i==0 ? new Color(0.71f,0.60f,0.41f) : new Color(0.37f,0.42f,0.36f),seed+i,5);
            }
            for(int i=0;i<17;i++)
            {
                Vector3 basePos=p+side*Range(-0.54f,0.54f)+outwards*Range(0.04f,0.34f);
                Vector3 tip=Dir(i*2.4f)*Range(0.11f,0.32f)+Vector3.up*Range(0.37f,0.84f);
                Leaf(g,basePos,tip,0.064f,new Color(0.17f,0.51f,0.072f));
                if (i%8==0)
                    Cluster(g,basePos+tip-Vector3.up*0.038f,new Vector3(0.046f,0.22f,0.046f),
                        new Color(0.42f,0.156f,0.032f),i,5);
            }
            if (seed%3==0 || seed%5==0) return;
            for(int i=0;i<5;i++)
            {
                Vector3 pad=p+side*(i*0.42f-0.86f)-outwards*(0.46f+i%2*0.42f)+Vector3.up*0.034f;
                float radius=Range(0.14f,0.31f);
                Color c=new Color(0.128f,0.49f,0.115f)*Range(0.78f,1.18f);
                int j=g.Add(pad,c*0.52f);
                for (int n=0;n<=10;n++)
                {
                    int k=g.Add(pad+Dir(n*0.58f+i)*radius+Vector3.up*0.019f,c);
                    if (n>0) g.Triangle(j,k-1,k);
                }
                if (i==1) Bloom(pad+Vector3.up*0.046f,0.158f,new Color(1,0.38f,0.48f));
            }
        }

        private void Willow(Geometry g,Vector3 p,float scale)
        {
            Shadow(p,1.68f*scale,1.18f*scale,0.63f);
            Cluster(g,p-Vector3.up*0.09f,new Vector3(0.26f,2.65f,0.27f)*scale,new Color(0.29f,0.114f,0.031f),0);
            for(int i=0;i<9;i++)
            {
                Vector3 dir=Dir(i*2.40f);
                Vector3 center=p+(dir*(i==8 ? 0 : 0.79f)+Vector3.up*(1.24f+i*0.121f))*scale;
                Color tint=Color.Lerp(new Color(0.018f,0.236f,0.11f),new Color(0.33f,0.64f,0.095f),i/8f);
                Cluster(g,center,new Vector3(1,1.44f,0.91f)*scale,tint,i,7);
                for(int j=0;j<5;j++)
                {
                    Vector3 ray=Dir(i*2.4f+(j-2)*0.42f);
                    Vector3 tip=center+(ray*0.87f+Vector3.down*Range(0.05f,0.87f))*scale;
                    Vector3 span=Vector3.Cross(ray,Vector3.up)*0.165f*scale;
                    Vector3 mid=center+ray*0.90f*scale;
                    int k=g.Add(center+Vector3.up*0.86f*scale,tint);
                    g.Add(mid-span,tint*1.16f,0.043f);
                    g.Add(tip,tint*1.50f,0.13f);
                    g.Add(mid+span,tint*0.79f,0.043f);
                    g.Quad(k);
                }
            }
        }

        // Rasterise a periodic field of overlapping billows once. Three channels, one texture fetch.
        private static Texture2D PaintSky()
        {
            const int size=256;
            var data=new Color32[size*size];
            var rng=new System.Random(6253);
            for(int group=0;group<16;group++)
            {
                float x0=(group%4+0.06f+0.60f*(float)rng.NextDouble())*64;
                float y0=(group/4+0.21f+0.62f*(float)rng.NextDouble())*64;
                float scale=0.51f+(float)rng.NextDouble()*0.60f;
                for (int i=0;i<7;i++)
                {
                    int x=(int)(x0+scale*(i-3)*6);
                    int y=(int)(y0+scale*(rng.Next(-6,7)+Mathf.Sin(i*0.57f)*7));
                    float r=scale*(rng.Next(8,13)+4-Mathf.Abs(i-3)*1.65f);
                    int reach=Mathf.CeilToInt(r+10);
                    for(int dv=-reach;dv<=reach;dv++)
                    for(int du=-reach;du<=reach;du++)
                    {
                        float h=r-Mathf.Sqrt(du*du+dv*dv*1.34f);
                        int index=((y+dv)&255)*size+((x+du)&255);
                        Color prev=data[index];
                        float mask=SCurve(-1.55f,1.35f,h);
                        float light=SCurve(-0.68f,0.80f,(dv+du*0.32f)/r);
                        float soft=SCurve(-9,4,h);
                        data[index]=new Color(Mathf.Max(prev.r,mask),Mathf.Max(prev.g,light*mask),Mathf.Max(prev.b,soft),1);
                    }
                }
            }
            var map=new Texture2D(size,size,TextureFormat.RGBA32,true,true)
                { name="Cumulus",wrapMode=TextureWrapMode.Repeat,hideFlags=HideFlags.DontSave };
            map.SetPixels32(data);
            map.Apply(true,true);
            return map;
        }

        private void DrawWaterside(Camera cam)
        {
            if (waterMesh==null) return;
            void Draw(Mesh mesh,Material mat,Matrix4x4 model)
                => Graphics.DrawMesh(mesh,model,mat,0,cam,0,null,ShadowCastingMode.Off,false,null,LightProbeUsage.Off);
            Draw(waterMesh,waterPaint,Matrix4x4.identity);
            Draw(shoreMesh,leaves,Matrix4x4.identity);
            for(int i=0;i<fringes.Length;i++)
            {
                Draw(fringes[i],leaves,Matrix4x4.identity);
                Draw(willows[i],leaves,Matrix4x4.identity);
                Draw(willows[i],mirror,Matrix4x4.identity);
            }
            foreach (Renderer root in shoalRoots)
            {
                if (root==null || !root.enabled || !root.gameObject.activeInHierarchy) continue;
                Vector3 p=root.bounds.center;
                Draw(shoal,leaves,Matrix4x4.Translate(new Vector3(p.x,Sea-0.04f,p.z)));
            }
            foreach (var bridge in crossings)
                if (bridge!=null && bridge.gameObject.activeInHierarchy)
                    Draw(bridge.sharedMesh,mirror,bridge.transform.localToWorldMatrix);
            Draw(cloudSheet,vapor,Matrix4x4.identity);
        }

        private void ReleaseWaterside()
        {
            if (oldCreek==null && waterMesh==null) return;
            if (oldCreek!=null) oldCreek.enabled=true;
            if (oldBanks!=null) oldBanks.enabled=true;
            if (sky!=null && Shader.GetGlobalTexture("_RanchSky")==sky)
                Shader.SetGlobalTexture("_RanchSky",Texture2D.blackTexture);
            if (Shader.GetGlobalTexture("_RanchShore")==oldBed)
                Shader.SetGlobalTexture("_RanchShore",Texture2D.blackTexture);
            Release(oldBed);
            Release(sky);
            Release(cloudSheet);
            Release(shoreMesh);
            Release(shoal);
            foreach (Mesh m in fringes) Release(m);
            foreach (Mesh m in willows) Release(m);
            Release(waterMesh);
            Release(mirror);
            Release(vapor);
            if (pondBounds!=null)
            {
                pondBounds.SetActive(false);
                Release(pondBounds);
                foreach(Mesh hull in pondHull) Release(hull);
            }
        }
    }
}
