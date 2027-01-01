using UnityEngine;
using UnityEngine.Rendering;
using Geometry = CozyMowRanch.RanchMeadow.Geometry;

namespace CozyMowRanch
{
    public partial class RanchV10System
    {
        // Shared vertex-colour shader for the starter props and farm tools.
        private Material _starterPaint;
        private Mesh _pressMesh, _crankMesh, _balerMesh, _wildMesh;

        internal void ReleaseStarterArt()
        {
            if (_starterPaint != null) Object.Destroy(_starterPaint);
            if (_pressMesh != null) Object.Destroy(_pressMesh);
            if (_crankMesh != null) Object.Destroy(_crankMesh);
            if (_balerMesh != null) Object.Destroy(_balerMesh);
            if (_wildMesh != null) Object.Destroy(_wildMesh);
            foreach (Mesh mesh in _farmMeshes)
                if (mesh != null) Object.Destroy(mesh);
            ReleaseWardrobe();
            _starterPaint = null;
            _pressMesh = _crankMesh = _balerMesh = _wildMesh = null;
        }

        private Material StarterPaint
        {
            get
            {
                if (_starterPaint == null)
                    _starterPaint = new Material(Resources.Load<Shader>("Materials/MeadowDetails"))
                        { name = "Sunrise starter paint", hideFlags = HideFlags.DontSave };
                return _starterPaint;
            }
        }

        private void AttachStarterArt(Transform root, Mesh mesh)
        {
            root.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = root.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = StarterPaint;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.lightProbeUsage = LightProbeUsage.Off;
        }

        private static partial class StarterArt
        {
            private static readonly Color Pine = new Color(0.012f,0.25f,0.14f);
            private static readonly Color Oak = new Color(0.48f,0.19f,0.056f);
            private static readonly Color Bark = new Color(0.16f,0.054f,0.026f);
            private static readonly Color Honey = new Color(1f,0.56f,0.082f);
            private static readonly Color Cream = new Color(1f,0.86f,0.53f);
            private static readonly Color Red = new Color(0.95f,0.057f,0.026f);
            private static readonly Color Iron = new Color(0.043f,0.082f,0.094f);

            private static Vector3 Dir(float radians) => new Vector3(Mathf.Cos(radians), 0f, Mathf.Sin(radians));

            // A four-sided profile makes a plank. Wider profiles form the hoops and tapered vats.
            private static void Form(Geometry g, float x, float z, float y, float w, float d, float h,
                Color c, int sides = 4, float taper = 1f, bool cap = true)
            {
                Vector3 origin = new Vector3(x,y,z);
                Vector3 top = origin + Vector3.up*h;
                float step = 2f*Mathf.PI/sides;
                int center = cap ? g.Add(top,c*1.12f) : -1;
                for (int i=0; i<sides; i++)
                {
                    Vector3 a = Dir((i+0.5f)*step);
                    Vector3 b = Dir((i+1.5f)*step);
                    float brightness = 0.69f + 0.12f*(a.z+b.z) - 0.075f*(a.x+b.x);
                    Vector3 size = new Vector3(w,0,d)*(sides==4 ? 0.707107f : 0.5f);
                    a = Vector3.Scale(a,size);
                    b = Vector3.Scale(b,size);
                    int k = g.Add(origin+a,c*(brightness*0.66f));
                    g.Add(origin+b,c*(brightness*0.66f));
                    g.Add(top+b*taper,c*brightness);
                    g.Add(top+a*taper,c*brightness);
                    g.Quad(k);
                    if (!cap) continue;
                    int j = g.Add(top+a*taper,c);
                    g.Add(top+b*taper,c);
                    g.Triangle(center,j,j+1);
                }
            }

            private static void StationRing(Geometry g, float z)
            {
                for (int i=0; i<40; i++)
                {
                    Vector3 p = new Vector3(0,0.027f,z);
                    Vector3 a=Dir(i*0.15708f), b=Dir((i+1)*0.15708f);
                    int k = g.Add(p+a*1.01f,Cream);
                    g.Add(p+b*1.01f,Cream);
                    g.Add(p+b*1.09f,Color.white);
                    g.Add(p+a*1.09f,Color.white);
                    g.Quad(k);
                }
            }

            public static Mesh Workshop(bool juice)
            {
                var g = new Geometry();
                StationRing(g,juice ? -1.55f : 1.55f);
                // Low trestle platform with a shadow lip and separate tongue-and-groove planks.
                Form(g,0,0,0,2.06f,1.48f,0.09f,Bark,8);
                for (int i=-2; i<=2; i++)
                    Form(g,0,i*0.29f,0.09f,2.16f,0.28f,0.11f, i%2==0 ? Oak : Oak*1.18f);
                if (juice)
                {
                    Form(g,-0.22f,0,0.2f,1.43f,1.43f,0.21f,Bark,16,0.93f);
                    Form(g,-0.22f,0,0.41f,1.23f,1.23f,1.07f,Red,16,1.09f);
                    for (int i=0; i<16; i++)
                    {
                        var d = Dir(i*0.392699f);
                        Form(g,-0.22f+d.x*0.642f,d.z*0.642f,0.49f,0.025f,0.025f,0.91f,Bark);
                    }
                    foreach(float h in new[]{0.46f,1.32f})
                    {
                        Form(g,-0.22f,0,h,1.39f,1.39f,0.11f,Iron,16,1,false);
                        Form(g,-0.22f,0,h+0.1f,1.4f,1.4f,0.035f,Honey,16,1,false);
                    }
                    Form(g,-0.22f,0,1.47f,1.54f,1.54f,0.12f,Oak,16,0.95f);
                    Form(g,-0.22f,0,1.59f,1.33f,1.33f,0.06f,Cream,16,0.95f);
                    Form(g,-0.22f,0,1.65f,0.59f,0.59f,0.09f,Iron,12);
                    Form(g,0.82f,-0.15f,0.84f,0.9f,0.23f,0.19f,Honey);
                    Form(g,1.16f,-0.15f,0.69f,0.24f,0.24f,0.27f,Oak,10);
                    Form(g,1.16f,-0.15f,0.66f,0.29f,0.29f,0.09f,Honey,10);
                    for (int j=0;j<3;j++)
                        Form(g,1.66f,j*0.31f-0.31f,0.01f,1.1f,0.30f,0.08f,Oak*1.25f);
                    // Open crate of ripe fruit by the intake.
                    Form(g,-1.25f,0.29f,0.04f,0.88f,0.77f,0.48f,Oak);
                    Form(g,-1.25f,0.29f,0.48f,0.94f,0.83f,0.07f,Oak*1.55f);
                    for (int j=0;j<6;j++)
                    {
                        float x = -1.52f+(j%3)*0.27f, z=0.13f+(j/3)*0.32f;
                        Form(g,x,z,0.55f,0.29f,0.29f,0.14f,Red,8,0.7f);
                        Form(g,x,z,0.69f,0.15f,0.15f,0.04f,Pine,5,0.35f);
                    }
                }
                else
                {
                    Form(g,0,0,0.2f,2.04f,1.32f,0.94f,Pine,8);
                    Form(g,0,0,1.13f,2.14f,1.42f,0.11f,Honey,8,0.96f);
                    Form(g,-0.33f,0,1.24f,0.81f,0.74f,0.45f,Oak,4,1.5f);
                    Form(g,-0.33f,0,1.69f,1.33f,1.2f,0.09f,Oak*1.5f);
                    Form(g,-0.33f,0,1.78f,1.15f,1.02f,0.02f,Bark);
                    for (int j=0; j<8; j++)
                        Form(g,-0.33f+Dir(j*2.4f).x*0.29f,Dir(j*2.4f).z*0.26f,1.80f,0.13f,0.13f,0.17f+j%3*0.09f,Honey,4,0.3f);
                    Form(g,0.57f,0,1.24f,0.46f,0.46f,0.34f,Iron,10);
                    Form(g,0.57f,0,1.58f,0.54f,0.54f,0.11f,Red,10,0.85f);
                    for (int i=-2;i<=2;i++) Form(g,i*0.22f,-0.64f,0.55f,0.12f,0.055f,0.37f,Cream);
                    Form(g,1.49f,0,0.21f,1.13f,0.8f,0.11f,Oak);
                    for (int j=0;j<5;j++) Form(g,1.06f+j*0.2f,0,0.32f,0.16f,0.78f,0.09f,Honey);
                }
                return g.Finish(juice ? "Cider press" : "Clover baler");
            }

            public static Mesh Handle()
            {
                var g = new Geometry();
                Form(g,0,0,0,0.27f,0.27f,0.22f,Honey,10);
                Form(g,0.34f,0,0.16f,0.89f,0.17f,0.12f,Iron);
                Form(g,0.68f,0,0.28f,0.18f,0.18f,0.34f,Red,10,1.14f);
                Form(g,0.68f,0,0.62f,0.22f,0.22f,0.05f,Honey,10);
                return g.Finish("Turning press handle");
            }

            public static Mesh Grass()
            {
                var g = new Geometry();
                for(int i=0;i<29;i++)
                {
                    var direction = Dir(i*2.4f);
                    float spread = (float)i/29f;
                    Vector3 p = direction*spread*0.53f;
                    Vector3 side = Vector3.Cross(direction,Vector3.up)*0.115f;
                    var mid = p + Vector3.up*(0.47f-spread*0.21f) + direction*0.09f;
                    var tip = p + Vector3.up*(0.94f-spread*0.53f+i%3*0.082f) + direction*(0.14f+0.28f*spread);
                    var green = new Color(0.09f,0.38f,0.019f);
                    int k = g.Add(p-side*0.54f, Pine*0.5f);
                    g.Add(p+side*0.54f,Pine*0.5f);
                    g.Add(mid+side,green,0.035f);
                    g.Add(mid-side,green*1.25f,0.035f);
                    g.Add(tip,i%4==0 ? new Color(1f,0.84f,0.14f) : new Color(0.44f,0.79f,0.06f),0.10f);
                    g.Quad(k);
                    g.Triangle(k+2,k+3,k+4);
                }
                return g.Finish("Wild oats");
            }
        }
    }
}
