using System.Collections.Generic;
using UnityEngine;

namespace CozyMowRanch
{
    internal sealed partial class RanchMeadow
    {
        // Share the new crowns without moving any gather node, collider or unlock root.
        private readonly Dictionary<Mesh,Mesh> crowns = new Dictionary<Mesh,Mesh>();
        private readonly List<(MeshFilter filter,Mesh mesh,MeshRenderer renderer,Material material)> pines =
            new List<(MeshFilter,Mesh,MeshRenderer,Material)>();

        private bool DressPine(MeshRenderer renderer)
        {
            if (!renderer.TryGetComponent<MeshFilter>(out var filter)) return false;
            Mesh original = filter.sharedMesh;
            if (original == null || !original.name.StartsWith("PineTree_") ||
                renderer.isPartOfStaticBatch || renderer.transform.up.y < 0.95f) return false;
            if (!crowns.TryGetValue(original,out Mesh mesh))
            {
                var g = new Geometry();
                Bounds b = original.bounds;
                bool dark = original.name.Contains("Dark");
                Color needle = dark ? new Color(0.018f,0.245f,0.13f) : new Color(0.082f,0.38f,0.09f);
                for (int tier=-1;tier<3;tier++)
                {
                    float y = tier<0 ? 0 : 0.145f+tier*0.205f;
                    float radius = tier<0 ? 0.225f : 0.99f-0.195f*tier;
                    Color c = tier<0 ? new Color(0.35f,0.134f,0.042f) :
                        Color.Lerp(needle,new Color(0.42f,0.68f,0.09f),tier*(dark ? 0.10f : 0.18f));
                    for (int i=0;i<12;i++)
                    {
                        Vector3 Point(int j, int ring)
                        {
                            j %= 12;
                            Vector3 ray = Dir(j*0.523599f+tier*0.77f);
                            float tooth = j%2 == 0 ? 1 : 0.77f;
                            float w = tier<0 ? (ring==0 ? 1 : 0.59f) :
                                ring==0 ? tooth : ring==1 ? 0.72f : 0.035f;
                            float h = tier<0 ? ring*0.18f : ring==0 ? (1-tooth)*0.32f :
                                ring==1 ? 0.131f : 0.432f;
                            Vector3 local = ray*radius*w + new Vector3(tier*0.044f,0,0.035f*Mathf.Sin(tier*4));
                            return new Vector3(b.center.x+local.x*b.extents.x,b.min.y+(y+h)*b.size.y,
                                b.center.z+local.z*b.extents.z);
                        }
                        Vector3 dir = Dir((i+0.5f)*0.523599f+tier*0.77f);
                        Color lit = c*(0.84f+0.28f*dir.x-0.10f*dir.z+(i%2)*0.12f);
                        int k = g.Add(Point(i,0),lit*0.50f);
                        g.Add(Point(i+1,0),lit*0.48f);
                        g.Add(Point(i+1,1),lit);
                        g.Add(Point(i,1),lit);
                        g.Quad(k);
                        g.Add(Point(i,2),lit*1.43f,tier<0 ? 0 : 0.042f);
                        g.Add(Point(i+1,2),lit*1.43f,tier<0 ? 0 : 0.042f);
                        g.Quad(k+2);
                    }
                }
                mesh = g.Finish("Cedar " + original.name);
                crowns.Add(original,mesh);
            }
            pines.Add((filter,original,renderer,renderer.sharedMaterial));
            filter.sharedMesh = mesh;
            renderer.sharedMaterial = leaves;
            return true;
        }

        private void RestorePines()
        {
            foreach (var p in pines)
            {
                if (p.filter == null || p.renderer == null || p.filter.sharedMesh != crowns[p.mesh]) continue;
                p.filter.sharedMesh = p.mesh;
                p.renderer.sharedMaterial = p.material;
            }
            foreach (Mesh mesh in crowns.Values) Release(mesh);
        }

        // Irregular bevelled silhouettes. Duplicate faces to keep facets crisp in the vertex paint.
        internal static void Cluster(Geometry g, Vector3 basePos, Vector3 size, Color c, float phase, int sides=7)
        {
            Vector3 Point(int i, float height)
            {
                float angle = (i%sides)*2*Mathf.PI/sides + phase;
                float width = 0.92f+0.12f*Mathf.Sin(3*angle+phase);
                Vector3 ray = Dir(angle+height*0.21f)*(height>0.5f ? 0.56f : 1)*width;
                ray.y = height*(1+0.135f*Mathf.Cos(angle-1));
                return basePos + Vector3.Scale(size,ray);
            }
            for (int i=0;i<sides;i++)
            {
                float a = (i+0.5f)*2*Mathf.PI/sides+phase;
                Color face = c*(0.71f+0.21f*Mathf.Cos(a+0.38f));
                int j = g.Add(Point(i,0),face*0.48f);
                g.Add(Point(i+1,0),face*0.48f);
                g.Add(Point(i+1,0.36f),face*0.90f);
                g.Add(Point(i,0.36f),face*0.90f);
                g.Quad(j);
                g.Add(Point(i,0.84f),face*1.28f);
                g.Add(Point(i+1,0.84f),face*1.28f);
                g.Quad(j+2);
                g.Add(basePos+Vector3.up*size.y,c*1.29f);
                g.Triangle(j+4,j+5,j+6);
            }
        }

        private void DressVillage()
        {
            // Worn steps on the lane, with a clear strip to each side for the guide and entrances.
            for (int i=0;i<14;i++)
            {
                bool across = i>=9;
                Vector3 p = across ? new Vector3(-1.3f-(i-9)*1.02f,0.012f,-33.15f+Range(-0.19f,0.19f)) :
                    new Vector3(Range(-0.25f,0.25f),0.012f,-41.7f+i*1.05f);
                var size = new Vector3(Range(0.37f,0.59f),0.046f,Range(0.26f,0.42f));
                if (across) size = new Vector3(size.z,size.y,size.x);
                Cluster(petals,p,size,new Color(0.75f,0.53f,0.34f)*Range(0.87f,1.04f),i);
                Shadow(p,0.64f,0.46f,0.26f);
                for (int j=0;j<3;j++)
                {
                    Vector3 chip = p+Dir(i+j*0.41f)*Range(0.63f,1.1f);
                    Cluster(petals,chip,new Vector3(0.11f,0.04f,0.07f)*Range(0.6f,1.4f),
                        new Color(0.88f,0.62f,0.37f),i+j,5);
                }
            }
            for (int side=-1;side<=1;side+=2)
            {
                Vector3 pos = new Vector3(4.45f*side,0.055f,-39.74f);
                Orchard(pos,side);
                for (int j=0;j<4;j++)
                {
                    Vector3 p = pos + new Vector3(side*0.3f,0,-0.8f-j*0.84f);
                    Timber(p,0.085f,0.085f,0.84f);
                    if (j<3)
                    {
                        Timber(p+new Vector3(0,0.34f,-0.42f),0.048f,0.46f,0.14f);
                        Timber(p+new Vector3(0,0.63f,-0.42f),0.048f,0.46f,0.14f);
                    }
                    Shadow(p,0.44f,0.61f,0.46f);
                }
            }
            foreach (var pair in new[]{new Vector2(-5,-37),new Vector2(3.5f,-38.4f),
                new Vector2(-5.6f,-40.8f),new Vector2(-19.9f,-31),new Vector2(-13,-35.3f),
                new Vector2(5.3f,-33),new Vector2(-4.5f,-29.1f),new Vector2(-9.96f,-36.1f),
                new Vector2(9.4f,-39),new Vector2(19.35f,-35.4f),new Vector2(12,-31.6f)})
            {
                Vector3 p = new Vector3(pair.x,0.045f,pair.y);
                Shadow(p,1.28f,0.89f,0.56f);
                for (int i=0;i<6;i++)
                {
                    Vector3 q = p + Dir(i*2.4f)*Range(0.18f,0.74f);
                    Cluster(petals,q,new Vector3(0.39f,0.55f,0.37f)*Range(0.67f,1.1f),
                        i%2==0 ? new Color(0.17f,0.49f,0.05f) : new Color(0.054f,0.32f,0.1f),i,6);
                    Bloom(q+Vector3.up*Range(0.46f,0.59f),0.146f,i%2==0 ?
                        new Color(1,0.29f,0.16f) : new Color(1,0.84f,0.38f));
                }
            }
            Shadow(new Vector3(0,0.068f,-44.6f),5.8f,2.6f,0.77f);
            Shadow(new Vector3(-7.6f,0.066f,-36.9f),1.88f,0.95f,0.68f);
        }

        private void Orchard(Vector3 p, int side)
        {
            Shadow(p+new Vector3(-0.5f,0,0.42f),2.32f,1.74f,0.66f);
            Timber(p,0.16f,0.15f,1.64f);
            for (int i=0;i<6;i++)
            {
                Vector3 q = p+Dir(i*2.40f)*0.68f+Vector3.up*(1.04f+i*0.17f);
                Cluster(petals,q,new Vector3(0.96f,1.27f,0.88f),
                    Color.Lerp(new Color(0.016f,0.26f,0.11f),new Color(0.36f,0.61f,0.056f),i*0.18f),side+i,8);
                for (int j=0;j<3;j++)
                {
                    Vector3 branch = q+Dir(2.1f*j+i*0.55f)*0.68f+Vector3.up*0.38f;
                    Color bud = j==1 ? new Color(0.26f,0.59f,0.06f) : new Color(0.13f,0.45f,0.09f);
                    Cluster(petals,branch,new Vector3(0.48f,0.78f,0.49f),bud,j+i);
                    Bloom(branch+Vector3.up*0.78f,0.16f,new Color(1,0.76f,0.60f));
                }
            }
            Bouquet(p+new Vector3(-0.4f,0,-0.38f));
        }
    }
}
