using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace CozyMowRanch
{
    // V10 ground dressing. Two shared meshes, no per-plant transforms, physics or textures.
    internal sealed class RanchMeadow
    {
        private sealed class Geometry
        {
            public readonly List<Vector3> vertices = new List<Vector3>();
            public readonly List<Color32> colors = new List<Color32>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<int> indices = new List<int>();

            public int Add(Vector3 p, Color c, float u=0, float v=0)
            {
                vertices.Add(p);
                colors.Add(c);
                uv.Add(new Vector2(u,v));
                return vertices.Count - 1;
            }

            public void Triangle(int a,int b,int c)
            {
                indices.Add(a);
                indices.Add(b);
                indices.Add(c);
            }

            public void Quad(int a)
            {
                Triangle(a,a+1,a+2);
                Triangle(a,a+2,a+3);
            }

            public Mesh Finish(string name)
            {
                var mesh = new Mesh { name = name, hideFlags = HideFlags.DontSave };
                mesh.SetVertices(vertices);
                mesh.SetColors(colors);
                mesh.SetUVs(0,uv);
                mesh.SetTriangles(indices,0);
                return mesh;
            }
        }

        private Geometry petals = new Geometry();
        private Geometry shade = new Geometry();
        private readonly List<int> contactIndices;
        private readonly System.Random random = new System.Random(761);
        private readonly List<Renderer> props = new List<Renderer>();
        private readonly List<int> visible = new List<int>();
        private readonly int fixedIndices;
        private readonly bool[] shown;
        public int Triangles => (int)(foliage.GetIndexCount(0) + contact.GetIndexCount(0))/3;
        private readonly Mesh foliage, contact;
        private readonly Material leaves, shadows;
        private float nextRefresh;

        public RanchMeadow(Bounds[] beds)
        {
            var shader = Resources.Load<Shader>("Materials/MeadowDetails");
            leaves = new Material(shader) { hideFlags = HideFlags.DontSave };
            shadows = new Material(shader) { hideFlags = HideFlags.DontSave, renderQueue = 2980 };
            shadows.SetFloat("_WriteDepth",0);
            shadows.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            shadows.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            shadows.EnableKeyword("_CONTACT");

            for (int group=0;group<3;group++)
            {
                Bounds area = beds[group*3];
                for (int i=1;i<3;i++) area.Encapsulate(beds[group*3+i]);
                FieldEdges(area);
            }
            Banks();
            // Add the soft ovals under the waterline before indexing the prop contacts.
            Shadow(new Vector3(5.2f,0.128f,-1.65f),2.45f,1.52f,0.64f);
            // Keep the market gable clear, with a curved striped valance above the counters.
            var canopy = GameObject.Find("Shop_FlatAwning_Overlay");
            if (canopy != null && canopy.TryGetComponent<Renderer>(out var roof)) MarketAwning(roof.bounds);
            // Flower pockets around the barn, the market and the approaches to the pens.
            Vector2[] pockets = {
                new Vector2(-17.6f,19), new Vector2(-23.8f,18.8f), new Vector2(-16,23.4f),
                new Vector2(-12.9f,-13.7f), new Vector2(-18,-14.8f), new Vector2(-6.5f,-23.5f),
                new Vector2(6.8f,-23.7f), new Vector2(-5.7f,-18.8f), new Vector2(6,-18.7f),
                new Vector2(-4.3f,-14.2f), new Vector2(4.6f,-14.1f), new Vector2(9.8f,-10),
                new Vector2(12,-23.7f), new Vector2(18.4f,-23.6f), new Vector2(12.5f,-15.5f),
                new Vector2(-5.2f,14.4f), new Vector2(14.6f,14.4f), new Vector2(12.5f,9f)
            };
            foreach (var p in pockets) Bouquet(new Vector3(p.x,0.025f,p.y));
            fixedIndices = shade.indices.Count;
            AddContacts();
            shown = new bool[props.Count];
            foliage = petals.Finish("Field borders and river plants");
            contact = shade.Finish("Soft contact shadows");
            visible.Capacity = shade.indices.Count;
            petals = null;
            contactIndices = shade.indices;
            shade = null;
            foliage.UploadMeshData(true);
        }

        private static Vector3 Dir(float a) => new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
        private float Range(float a,float b) => Mathf.Lerp(a,b,(float)random.NextDouble());

        private void Shadow(Vector3 p,float w,float d,float opacity)
        {
            var c = new Color(0,0,0,opacity);
            int k = shade.Add(p+new Vector3(-w,0,-d),c,-1,-1);
            shade.Add(p+new Vector3(-w,0,d),c,-1,1);
            shade.Add(p+new Vector3(w,0,d),c,1,1);
            shade.Add(p+new Vector3(w,0,-d),c,1,-1);
            shade.Quad(k);
        }

        private void AddContacts()
        {
            // Static scenery can be unlocked or cleared. Keep its shadow tied to visibility.
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var b = r.bounds;
                var e = b.extents;
                if (b.min.y > 0.6f || b.min.y < -0.2f || e.y < 0.09f || e.x > 6 || e.z > 5) continue;
                if (Mathf.Abs(b.center.x)>36 || Mathf.Abs(b.center.z)>36) continue;
                bool prop = false;
                for (Transform tr=r.transform; tr!=null; tr=tr.parent)
                {
                    string n = tr.name;
                    if (n == "CropVisualRoot" || n.StartsWith("Preview") || n.StartsWith("Item_")) break;
                    if (n == "Pallets" || n == "BoundObstacles" || n.StartsWith("Obstacles_") ||
                        n == "Landmarks_SouthBank" || n == "Landmarks_NorthBank" || n == "V103_Landmarks" ||
                        n == "V103_GatherNodes" || n == "BigBarn_Warehouse" || n.StartsWith("ShelfWoodFrame") ||
                        n.StartsWith("Lantern_") || n.StartsWith("Fence_") || n.StartsWith("AppleTree_"))
                    {
                        prop = true;
                        break;
                    }
                }
                if (!prop) continue;
                props.Add(r);
                Shadow(new Vector3(b.center.x,0.033f,b.center.z),e.x*1.50f+0.16f,e.z*1.50f+0.16f,0.49f);
            }
        }

        private void Leaf(Vector3 p,Vector3 tip,float width,Color green)
        {
            Vector3 side = Vector3.Cross(tip,Vector3.up).normalized * width;
            Vector3 middle = p + tip*0.48f + Vector3.up * width * 0.42f;
            int k = petals.Add(p,green*0.36f);
            petals.Add(middle-side,green*0.75f,0.018f);
            petals.Add(p+tip,green*1.35f,0.065f);
            petals.Add(middle+side,green,0.018f);
            petals.Quad(k);
        }

        private void Bloom(Vector3 p, float size, Color color)
        {
            int center = petals.Add(p + Vector3.up*0.024f,new Color(1,0.43f,0.012f),0.034f);
            for (int j=0;j<5;j++)
            {
                var dir = Dir(j*1.256637f);
                var side = Vector3.Cross(dir,Vector3.up);
                var tip = p + (dir + Vector3.up * 0.28f)*size;
                int k = petals.Add(p+dir*size*0.34f,color*0.78f,0.034f);
                petals.Add(tip-side*size*0.39f,color,0.034f);
                petals.Add(tip+dir*size*0.14f,color,0.034f);
                petals.Add(tip+side*size*0.39f,color,0.034f);
                petals.Quad(k);
                int a = petals.Add(p+Dir((j-0.5f)*1.256637f)*size*0.48f,new Color(1,0.60f,0.015f),0.034f);
                petals.Add(p+Dir((j+0.5f)*1.256637f)*size*0.48f,new Color(1,0.42f,0.005f),0.034f);
                petals.Triangle(center,a,a+1);
            }
        }

        private void Bouquet(Vector3 p)
        {
            Shadow(p,1.18f,0.63f,0.38f);
            Color accent = random.Next(2)==0 ? new Color(1,0.09f,0.085f) : new Color(1,0.53f,0.025f);
            for (int i=0;i<7;i++)
            {
                Vector3 root = p + Dir(2.4f*i)*Range(0.08f,0.39f) + Vector3.right*Range(-0.43f,0.43f);
                for (int j=0;j<5;j++)
                    Leaf(root,Dir(j*1.26f+i)*Range(0.15f,0.34f)+Vector3.up*Range(0.12f,0.42f),
                        0.095f,new Color(0.066f,0.36f,0.052f));
                if (i<5) Bloom(root+Vector3.up*Range(0.30f,0.44f),Range(0.105f,0.162f),i<2 ? accent : Color.white);
            }
        }

        private void FieldEdges(Bounds area)
        {
            // Keep the middle of each side clear for the player and pallet.
            for (int side=-1;side<=1;side+=2)
            for (int end=-1;end<=1;end+=2)
            {
                Vector3 p = new Vector3(area.center.x + side*(area.extents.x+0.24f),0.03f,
                                        area.center.z + end*(area.extents.z+0.23f));
                Bouquet(p-Vector3.right*(side*1.55f));
                Bouquet(p-Vector3.forward*(end*1.45f));
                for (int i=0;i<3;i++)
                {
                    Vector3 post = p - (i==0 ? Vector3.zero : i==1 ? Vector3.right*side : Vector3.forward*end)*0.94f;
                    Shadow(post,0.41f,0.36f,0.46f);
                    Timber(post,0.11f,0.11f,i==0 ? 0.73f : 0.60f);
                    if (i>0) Timber((post+p)*0.5f+Vector3.up*0.24f,i==1 ? 0.44f : 0.055f,i==2 ? 0.44f : 0.055f,0.17f);
                }
            }
        }

        private void Timber(Vector3 p,float x,float z,float h)
        {
            Color honey = new Color(0.69f,0.32f,0.105f);
            for (int i=0;i<4;i++)
            {
                Vector3 a = new Vector3(i<2 ? -x : x,0,i==0 || i==3 ? -z : z);
                Vector3 b = new Vector3(i==0 || i==3 ? -x : x,0,i<2 ? z : -z);
                Color c = honey * (0.56f+0.13f*i);
                int k=petals.Add(p+a,c*0.56f);
                petals.Add(p+b,c*0.56f);
                petals.Add(p+b+Vector3.up*h,c);
                petals.Add(p+a+Vector3.up*h,c);
                petals.Quad(k);
                int t=petals.Add(p+a+Vector3.up*h,new Color(1,0.63f,0.26f));
                petals.Add(p+b+Vector3.up*h,new Color(1,0.63f,0.26f));
                petals.Add(p+Vector3.up*(h+0.04f),honey);
                petals.Triangle(t,t+1,t+2);
            }
        }

        private void MarketAwning(Bounds b)
        {
            float step = b.size.x / 19;
            for (int i = 0; i < 19; i++)
            {
                Color c = i % 2 == 0 ? new Color(0.92f,0.048f,0.043f) : new Color(1,0.91f,0.76f);
                Vector3 a = new Vector3(b.min.x+i*step,b.max.y+0.38f,b.max.z);
                Vector3 edge = a + new Vector3(0,-0.44f,-b.size.z-0.21f);
                Vector3 span = Vector3.right * step;
                int k = petals.Add(a,c*0.78f);
                petals.Add(a+span,c*0.78f);
                petals.Add(edge+span,c);
                petals.Add(edge,c);
                petals.Quad(k);
                if (i%2 == 0)
                {
                    Vector3 bulb = edge + span*0.50f - new Vector3(0,0.24f,0.12f);
                    Glow(bulb,0.49f);
                }
                // Hem with a faceted scallop and a highlight along the rolled top.
                for (int j=0;j<=4;j++)
                {
                    float f = j/4f;
                    float depth = 0.13f+0.18f*Mathf.Sin(Mathf.PI*f);
                    int t = petals.Add(edge+span*f,c*1.11f);
                    petals.Add(edge+span*f-new Vector3(0,depth,0.045f),c*0.63f);
                    if (j>0)
                    {
                        petals.Triangle(t-2,t-1,t);
                        petals.Triangle(t,t-1,t+1);
                    }
                }
            }
        }

        // Same transparent mesh as the ground shadows. A warm core becomes visible at dusk.
        private void Glow(Vector3 p, float radius)
        {
            Vector3 right = Vector3.right * radius;
            Vector3 up = new Vector3(0,0.63f,0.78f)*radius;
            var c = new Color(1,0.54f,0.095f);
            int k = shade.Add(p-right-up,c,-1,-1);
            shade.Add(p-right+up,c,-1,1);
            shade.Add(p+right+up,c,1,1);
            shade.Add(p+right-up,c,1,-1);
            shade.Quad(k);
        }

        private void Banks()
        {
            // Hand-placed groups along the V10.3 meander, leaving the two bridge mouths open.
            Vector2[] banks = {
                new Vector2(-15.6f,2.9f),new Vector2(-13.4f,-2.5f),new Vector2(-8.1f,2.6f),
                new Vector2(-6.6f,-3.3f),new Vector2(-3.9f,2.15f),new Vector2(-0.2f,2.2f),
                new Vector2(2.1f,-3.8f),new Vector2(3.7f,2.38f),new Vector2(7.7f,-2.7f),
                new Vector2(8.2f,2.72f),new Vector2(13.8f,-2.5f),new Vector2(15.5f,2.8f)
            };
            foreach (var bank in banks)
            {
                var p = new Vector3(bank.x,0.04f,bank.y);
                float s = Mathf.Sign(p.z);
                Bouquet(p+new Vector3(0.52f,0.01f,0.55f*s));
                Shadow(p+Vector3.up*0.09f,1.25f,0.55f,0.52f);
                Glow(p + new Vector3(0.3f,0.85f,0.3f),0.27f);
                Glow(p + new Vector3(-0.42f,0.56f,-0.34f),0.18f);
                for (int i=0;i<26;i++)
                {
                    Vector3 root = p + Vector3.right*Range(-0.85f,0.85f) + Vector3.forward*Range(-0.18f,0.18f);
                    Leaf(root, Dir(i*2.4f)*Range(0.14f,0.42f)+Vector3.up*Range(0.34f,0.86f),
                        0.08f,new Color(0.16f,0.46f,0.065f));
                }
                // Notched floating pads, alternating light and dark leaves.
                if (random.Next(3) == 0) continue;
                int count = random.Next(3, 6);
                for (int i=0;i<count;i++)
                {
                    Vector3 pad = p+new Vector3(-0.65f+i*0.39f,0.10f,-s*(Range(0.53f,0.84f)+i%2*0.37f));
                    float size = Range(0.17f,0.29f);
                    Color green = new Color(0.13f,0.49f,0.13f) * Range(0.77f,1.22f);
                    Shadow(pad-Vector3.up*0.013f, size*1.6f, size*1.5f,0.52f);
                    int k=petals.Add(pad,green*0.54f);
                    for(int j=0;j<=8;j++)
                    {
                        int id=petals.Add(pad+Dir(j*0.70f+i)*size+Vector3.up*0.018f,green);
                        if(j>0) petals.Triangle(k,id-1,id);
                    }
                    if (i==2) Bloom(pad+Vector3.up*0.042f,0.17f,new Color(1,0.41f,0.57f));
                }
            }
        }

        public void Draw(Camera cam)
        {
            if (visible.Count==0 || Time.unscaledTime>=nextRefresh)
            {
                nextRefresh = Time.unscaledTime + 0.2f;
                bool changed = visible.Count == 0;
                for (int i = 0; i < props.Count; i++)
                {
                    var r = props[i];
                    bool active = r != null && r.enabled && r.gameObject.activeInHierarchy;
                    if (shown[i] != active) changed = true;
                    shown[i] = active;
                }
                if (changed) RefreshContacts();
            }
            Graphics.DrawMesh(foliage,Matrix4x4.identity,leaves,0,cam,0,null,ShadowCastingMode.Off,true,null,LightProbeUsage.Off);
            Graphics.DrawMesh(contact,Matrix4x4.identity,shadows,0,cam,0,null,ShadowCastingMode.Off,false,null,LightProbeUsage.Off);
        }

        private void RefreshContacts()
        {
            visible.Clear();
            for (int i=0; i<fixedIndices; i++) visible.Add(contactIndices[i]);
            for (int i=0; i<props.Count; i++)
            {
                if (!shown[i]) continue;
                for (int j=0; j<6; j++) visible.Add(contactIndices[fixedIndices+i*6+j]);
            }
            contact.SetTriangles(visible,0,false);
        }

        public void Dispose()
        {
            Release(foliage);
            Release(contact);
            Release(leaves);
            Release(shadows);
        }

        private static void Release(Object obj)
        {
            if(Application.isPlaying) Object.Destroy(obj);
            else Object.DestroyImmediate(obj);
        }
    }
}
