using UnityEngine;
using UnityEngine.Rendering;
using Geometry = CozyMowRanch.RanchMeadow.Geometry;

namespace CozyMowRanch
{
    public partial class RanchV10System
    {
        // The first 10 entries are shoppers. Staff identities follow hire order, not crop assignment.
        private enum Look
        {
            Uncle, Schoolboy, Granny, Pigtails, Baker, Fisher, Florist, Grandpa, Scout, Painter,
            Smith, Tomato, Wheat, Meadow, Clover, Honeybee, Rancher, Berry, Orchard, Mill, Count
        }
        private const int ShopperCount = (int)Look.Smith;
        private const int StaffCount = (int)Look.Count - (int)Look.Wheat;
        private readonly Mesh[] _headwear = new Mesh[(int)Look.Count];
        private Material _clothes;
        private MaterialPropertyBlock _palette;
        private Material _hatPaint;
        private readonly Mesh[] _extras = new Mesh[(int)Look.Count];

        private void ReleaseWardrobe()
        {
            foreach (var mesh in _headwear) if (mesh) Object.Destroy(mesh);
            if (_clothes) Object.Destroy(_clothes);
            foreach (var mesh in _extras) if (mesh) Object.Destroy(mesh);
            if (_hatPaint) Object.Destroy(_hatPaint);
        }

        // Exclude all outfits already in either line.
        // A departing customer can be matched if every other option is taken.
        private int PickCustomerLook()
        {
            int busy = 0, leaving = 0;
            foreach (var c in _customers)
            {
                if (c.state == "Leaving") leaving |= 1 << c.look;
                else busy |= 1 << c.look;
            }
            int all = (1 << ShopperCount) - 1;
            int available = all & ~(busy | leaving);
            if (available == 0) available = all & ~busy;
            int count = 0;
            for (int mask = available; mask != 0; mask &= mask - 1) count++;
            int choice = Random.Range(0, count);
            for (int i = 0; i < ShopperCount; i++)
                if ((available & (1 << i)) != 0 && choice-- == 0) return i;
            return 0;
        }

        private void DressCustomer(V10CustomerRuntime c)
        {
            string name = c.isVip ? "V10_Customer_VIP" : "V10_Customer";
            var prefab = _gm.Bindings?.prefabFarmer ?? _gm.Bindings?.prefabShopperBoy;
            c.visual = Own(_gm.V10SpawnByHeight(name,prefab,c.position,1.72f,0,Color.white));
            DressVillager(c.visual,(Look)c.look);
            if (c.visual != null)
                c.motion = c.visual.GetComponentInChildren<CozyMeshyPlayerMotion>(true);
        }

        private void DressVillager(Transform root, Look look)
        {
            if (root == null) return;
            var anim = root.GetComponentInChildren<Animator>();
            var skin = root.GetComponentInChildren<SkinnedMeshRenderer>();
            if (!anim || !anim.isHuman || !skin) return;
            var head = anim.GetBoneTransform(HumanBodyBones.Head);
            if (!head) return;
            var hero = _gm.Bindings.playerFootVisual;
            var reference = hero ? hero.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;

            // Renderer bounds include the animation envelope and the prefab hat. Use rig space.
            if (reference && reference.sharedMesh == skin.sharedMesh)
                root.localScale *= reference.transform.lossyScale.y / skin.transform.lossyScale.y;
            var oldHat = RanchGameManager.FindTransformByName(root,"OccupationalHat");
            if (oldHat) oldHat.gameObject.SetActive(false);
            int index=(int)look;
            var basis = reference ? reference.sharedMaterial : skin.sharedMaterial;
            if (!_headwear[index])
            {
                _headwear[index] = StarterArt.Headwear(look);
                _extras[index] = StarterArt.Accessory(look);
            }
            if (!_hatPaint)
            {
                _clothes = new Material(basis) { name="Town denim", hideFlags=HideFlags.DontSave };
                _clothes.EnableKeyword("_TOWN_OUTFIT");
                _palette = new MaterialPropertyBlock();
                _hatPaint = new Material(basis) { name="Town accessories", hideFlags=HideFlags.DontSave };
                _hatPaint.SetTexture("_BaseMap",Texture2D.whiteTexture);
                _hatPaint.SetColor("_BaseColor",Color.white);
                _hatPaint.SetFloat("_RimStrength",0.055f);
            }
            skin.sharedMaterial = _clothes;
            // Per-renderer overrides also work on the first frame of a crowded queue.
            StarterArt.Tailor(_palette,look);
            skin.SetPropertyBlock(_palette);
            anim.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            skin.updateWhenOffscreen = false;
            float scale = skin.transform.lossyScale.y / 0.719f;
            Attach("Hat_" + look,_headwear[index],head,
                head.position + root.rotation * new Vector3(-0.007f,0.18f,0.012f)*scale,root.rotation,0.56f);
            if (_extras[index])
            {
                var chest = anim.GetBoneTransform(HumanBodyBones.Chest) ?? anim.GetBoneTransform(HumanBodyBones.Spine);
                // The spawn pose has a turned shoulder and a tilted spine. Follow the ribcage,
                // independently of which way the head happens to be looking at spawn.
                Vector3 left = anim.GetBoneTransform(HumanBodyBones.LeftUpperArm).position;
                Vector3 right = anim.GetBoneTransform(HumanBodyBones.RightUpperArm).position;
                Vector3 shoulders = (left+right)*0.5f;
                Vector3 up = (shoulders-anim.GetBoneTransform(HumanBodyBones.Hips).position).normalized;
                var facing = Quaternion.LookRotation(Vector3.Cross(right-left,up),up);
                if (chest) Attach("Accessory_" + look,_extras[index],chest,shoulders+up*(0.107f*scale),facing,1);
            }

            void Attach(string name,Mesh mesh,Transform joint,Vector3 origin,Quaternion rotation,float size)
            {
                var part = new GameObject(name);
                part.layer = CozyOutlineUnifier.LayerOutlinedFine;
                part.transform.SetPositionAndRotation(origin,rotation);
                part.transform.localScale = Vector3.one*(size*scale);
                part.transform.SetParent(joint,true);
                part.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = part.AddComponent<MeshRenderer>();
                r.sharedMaterial = _hatPaint;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.lightProbeUsage = LightProbeUsage.Off;
            }
        }

        private static partial class StarterArt
        {
            // sRGB swatches. Denim, hair and complexion use the character's original UV and shading.
            private static Color Swatch(int value) => new Color32((byte)(value>>16),(byte)(value>>8),(byte)value,255);
            private static Color Dye(int value) => QualitySettings.activeColorSpace == ColorSpace.Linear
                ? Swatch(value).linear : Swatch(value);

            private static readonly (int denim,int hair,int coat,int trim,int tint)[] Outfit =
            {
                (0x386D6A,0x582E20,0xEFAD48,0x346E6C,0xF6D7BF),
                (0x4C8CA9,0x532B25,0x5EB3BA,0xDA4839,0xFFF2E8),
                (0x875E94,0xCDC3C7,0x9058AC,0xD76785,0xFFE6DC),
                (0xC24D56,0x964326,0xE9606B,0xF5BD4C,0xFFE9E1),
                (0xA94A36,0x532E22,0xDE653E,0xF3E1BF,0xDEAA86),
                (0x3F637E,0x70412E,0xECA53D,0x2E536E,0xEBC5A5),
                (0x388479,0xA74922,0x45957D,0xDA4D6C,0xFFF2E0),
                (0x41557B,0xBCBAB0,0x396598,0xD78E42,0xF6D3B3),
                (0x55834D,0x42252A,0x93B946,0xD74735,0xBF8A70),
                (0x514968,0x392536,0x47719C,0xB5384B,0xFFE0D1),
                (0x564240,0x693D27,0x8F4932,0xDA8F36,0xE3B690),
                (0xA64035,0x8F4025,0xD74230,0x4A863F,0xFFE2D3),
                (0x845328,0x713620,0xE8AF52,0x8E4726,0xE7C29F),
                (0x336A55,0x482323,0x39826E,0xE0B354,0xFBD8BD),
                (0x655E94,0x382436,0x795190,0xEEE3BA,0xFFE5D7),
                (0xAC6B28,0x4F3035,0xF5C052,0x46302B,0xEFC4A5),
                (0x415C72,0x793921,0x905537,0xB64333,0xE6B894),
                (0x953450,0x573431,0xB13661,0xF4B1AA,0xFFE3CC),
                (0x467E46,0x95512A,0x89AB52,0xE9D785,0xE8C9A7),
                (0x346286,0x452839,0x3E739A,0xE19947,0xFEDDC5)
            };

            public static void Tailor(MaterialPropertyBlock colors, Look look)
            {
                var p = Outfit[(int)look];
                colors.SetColor("_Denim",Swatch(p.denim));
                colors.SetColor("_Hair",Swatch(p.hair));
                colors.SetColor("_Complexion",Swatch(p.tint));
            }

            // Small sewn panels follow the chest. Width, drop and depth are relative to the head pivot.
            private static void Panel(Geometry g, float top, float bottom, float a, float b, float depth, Color color, float flare=0)
            {
                for (int row=0;row<2;row++)
                for (int i=0;i<=6;i++)
                {
                    float u=(i-3)/3f;
                    int j=g.Add(new Vector3(u*(row==0?a:b),row==0?top:bottom,
                        depth+row*flare-0.026f*u*u),color*(1f-row*0.13f));
                    if (row==1 && i>0)
                    {
                        g.Triangle(j-8,j-7,j);
                        g.Triangle(j-8,j,j-1);
                    }
                }
            }

            private static void Apron(Geometry g, Look look)
            {
                bool forge=look==Look.Smith;
                Color bib=forge ? Dye(0x8D4931) : Dye(0xFFE8BD);
                Color edge=forge ? Dye(0xE19B4B) : Dye(Outfit[(int)look].denim);
                Panel(g,-0.112f,-0.269f,0.071f,0.105f,0.135f,bib,0.011f);
                Panel(g,-0.264f,-0.335f,0.106f,0.117f,0.146f,bib);
                Panel(g,-0.304f,-0.321f,0.113f,0.115f,0.151f,edge);
                for (int s=-1;s<=1;s+=2)
                {
                    Rod(g,new(0.054f*s,-0.135f,0.119f),new(0.082f*s,-0.052f,0.039f),0.031f,0.029f,bib);
                    Rod(g,new(0.082f*s,-0.052f,0.039f),new(0.082f*s,-0.064f,-0.089f),0.029f,0.029f,bib);
                    Rod(g,new(0.082f*s,-0.064f,-0.089f),new(0,-0.16f,-0.136f),0.03f,0.032f,bib);
                    Rod(g,new(0,-0.16f,-0.136f),new(-0.079f*s,-0.26f,-0.111f),0.032f,0.033f,bib);
                    Lobe(g,new(0.05f*s,-0.132f,0.122f),Vector3.one*0.012f,edge);
                }
                Form(g,0,0,-0.272f,0.287f,0.249f,0.037f,edge,12);
                if (forge)
                {
                    // Hammer and cold chisel tucked into the leather tool roll.
                    Rod(g,new(-0.077f,-0.32f,-0.113f),new(-0.057f,-0.159f,-0.123f),0.024f,0.022f,Oak);
                    Rod(g,new(-0.116f,-0.162f,-0.12f),new(-0.008f,-0.17f,-0.12f),0.048f,0.04f,Dye(0x637884));
                    Rod(g,new(0.04f,-0.32f,-0.116f),new(0.077f,-0.12f,-0.11f),0.025f,0.018f,Dye(0xA6BFCA));
                    Form(g,0,-0.116f,-0.33f,0.179f,0.064f,0.097f,bib);
                    Form(g,0,-0.117f,-0.25f,0.187f,0.07f,0.023f,edge);
                    Panel(g,-0.17f,-0.245f,0.06f,0.061f,0.15f,Dye(0x683521));
                }
                else
                {
                    for(int s=-1;s<=1;s+=2)
                    {
                        Lobe(g,new(0.045f*s,-0.258f,-0.118f),new(0.048f,0.034f,0.021f),bib);
                        Rod(g,new(0,-0.262f,-0.132f),new(s*0.049f,-0.335f,-0.113f),0.023f,0.029f,bib);
                    }
                    Lobe(g,new(0,-0.259f,-0.135f),Vector3.one*0.024f,edge);
                    if (look==Look.Tomato)
                    {
                        Lobe(g,new(0,-0.201f,0.15f),new(0.044f,0.04f,0.013f),Red,10);
                        for(int s=-1;s<=1;s+=2)
                            Lobe(g,new(0.016f*s,-0.168f,0.154f),new(0.023f,0.012f,0.013f),Pine);
                    }
                    else
                    {
                        Lobe(g,new(0,-0.205f,0.148f),new(0.062f,0.037f,0.018f),Dye(0xD68933),10);
                        for(int i=-1;i<=1;i++)
                            Rod(g,new(i*0.026f,-0.186f,0.163f),new(i*0.026f+0.01f,-0.205f,0.166f),0.01f,0.008f,Cream);
                    }
                }
            }

            private static void FieldSatchel(Geometry g, Look look)
            {
                bool flowers=look==Look.Clover || look==Look.Florist;
                Color bag=Dye(0xBC743F);
                Color weave=Dye(0xEFBA6E);
                // Tapered bag with cross-body strap and a clasp, on the left hip.
                Rod(g,new(0.085f,-0.059f,0.062f),new(-0.035f,-0.188f,0.112f),0.032f,0.032f,bag);
                Rod(g,new(-0.035f,-0.188f,0.112f),new(-0.125f,-0.245f,0.068f),0.032f,0.032f,bag);
                Rod(g,new(-0.125f,-0.245f,0.068f),new(-0.121f,-0.253f,-0.119f),0.032f,0.032f,bag);
                Rod(g,new(0.085f,-0.059f,0.062f),new(0.084f,-0.06f,-0.076f),0.032f,0.032f,bag);
                Rod(g,new(0.084f,-0.06f,-0.076f),new(-0.067f,-0.244f,-0.16f),0.032f,0.032f,bag);
                Form(g,-0.058f,-0.133f,-0.331f,0.166f,0.098f,0.112f,bag,8,1.13f);
                Form(g,-0.058f,-0.133f,-0.242f,0.195f,0.12f,0.03f,weave,8);
                Lobe(g,new(-0.057f,-0.272f,-0.187f),Vector3.one*0.016f,Honey);
                if (flowers || look==Look.Wheat)
                {
                    for(int i=-1;i<=1;i++)
                    {
                        Vector3 p=new(-0.048f+i*0.052f,-0.122f-i*i*0.033f,-0.156f);
                        Rod(g,new(-0.058f,-0.24f,-0.14f),p,0.013f,0.01f,Pine);
                        if (!flowers) Lobe(g,p,new(0.019f,0.063f,0.021f),Honey);
                        else
                        {
                            for(int j=0;j<5;j++)
                            {
                                float a=j*1.257f;
                                Lobe(g,p+new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*0.023f,
                                    Vector3.one*0.016f,i==0 ? Dye(0xF57593) : Cream,6);
                            }
                            Lobe(g,p+Vector3.back*0.012f,Vector3.one*0.017f,Honey,6);
                        }
                    }
                }
            }

            public static Mesh Accessory(Look look)
            {
                bool pack = look==Look.Schoolboy || look==Look.Scout;
                bool apron = look==Look.Smith || look==Look.Tomato || look==Look.Baker;
                bool satchel = look==Look.Wheat || look==Look.Meadow || look==Look.Clover || look==Look.Florist || look==Look.Orchard;
                if (!pack && !apron && !satchel && look!=Look.Granny && look!=Look.Grandpa && look!=Look.Rancher)
                    return null;
                var g=new Geometry();
                Color trim=Dye(Outfit[(int)look].trim);
                if (apron) Apron(g,look);
                else if (satchel) FieldSatchel(g,look);
                else if (pack)
                {
                    Color hide=look==Look.Scout ? Dye(0x99502D) : Dye(0xDA9333);
                    Form(g,0,-0.121f,-0.29f,0.201f,0.112f,0.214f,hide,4,0.92f);
                    Lobe(g,new(0,-0.131f,-0.105f),new(0.118f,0.053f,0.069f),hide,10);
                    Form(g,0,-0.178f,-0.228f,0.15f,0.037f,0.09f,trim,4);
                    Form(g,0,-0.197f,-0.158f,0.035f,0.014f,0.061f,Oak,4);
                    Lobe(g,new(0,-0.148f,-0.209f),Vector3.one*0.014f,Cream);
                }
                else
                {
                    Lobe(g,new(0,-0.046f,0),new(0.119f,0.039f,0.102f),trim,12);
                    Panel(g,-0.05f,-0.136f,0.082f,0.007f,0.116f,trim);
                    Lobe(g,new(-0.061f,-0.067f,0.087f),Vector3.one*0.017f,Honey,8);
                    Lobe(g,new(-0.071f,-0.061f,-0.078f),Vector3.one*0.035f,trim,8);
                    Rod(g,new(-0.071f,-0.061f,-0.078f),new(-0.103f,-0.151f,-0.11f),0.042f,0.017f,trim);
                }
                g.indices.Reverse();
                var mesh=g.Finish(look+" detail");
                mesh.RecalculateNormals();
                return mesh;
            }

            public static Mesh Headwear(Look look)
            {
                var g=new Geometry();
                var palette=Outfit[(int)look];
                Color hair=Dye(palette.hair),coat=Dye(palette.coat),trim=Dye(palette.trim);
                Color white=Dye(0xFFF3D4);
                bool glasses = look==Look.Granny || look==Look.Grandpa || look==Look.Mill;
                bool moustache = look==Look.Uncle || look==Look.Grandpa || look==Look.Smith || look==Look.Rancher;
                void Puff(float x,float y,float z,float w,float h,float d,Color c,float roll=0,int n=8)
                {
                    int start=g.vertices.Count;
                    var center=new Vector3(x,y,z);
                    Lobe(g,center,new(w,h,d),c,n);
                    if (roll==0) return;
                    var rot=Quaternion.Euler(0,0,roll);
                    for (int i=start;i<g.vertices.Count;i++) g.vertices[i]=center+rot*(g.vertices[i]-center);
                }

                for (int s=-1;s<=1;s+=2)
                {
                    if (moustache)
                        Puff(s*0.055f-0.029f,1.146f,0.307f,0.071f,0.034f,0.037f,hair,-s*18,10);
                    if (glasses)
                    {
                        Color frame=look==Look.Granny ? Dye(0x8D4A30) : Iron;
                        Vector3 Ring(int i)
                        {
                            float a=i*Mathf.PI/7;
                            float x=Mathf.Cos(a)*0.086f;
                            return new Vector3(s*(0.127f+x)-0.024f,1.234f+Mathf.Sin(a)*0.082f,0.323f-x*0.32f);
                        }
                        for(int i=0;i<14;i++) Rod(g,Ring(i),Ring(i+1),0.018f,0.018f,frame);
                        Rod(g,Ring(0),new(s*0.302f,1.302f,0.025f),0.016f,0.016f,frame);
                        Rod(g,Ring(7),new(-0.024f,1.244f,0.348f),0.018f,0.018f,frame);
                    }
                }

                void Blossom(float x,float y,float z,Color c)
                {
                    for(int i=0;i<5;i++)
                    {
                        float a=i*1.257f;
                        Puff(x+Mathf.Cos(a)*0.052f,y+Mathf.Sin(a)*0.052f,z,0.041f,0.041f,0.034f,c);
                    }
                    Puff(x,y,z+0.02f,0.042f,0.042f,0.039f,Honey);
                }
                void Cap(Color color,Color band)
                {
                    Puff(0,1.52f,0,0.342f,0.218f,0.338f,color,0,16);
                    Form(g,0,0,1.443f,0.69f,0.679f,0.058f,band,18);
                    Puff(0,1.464f,0.313f,0.276f,0.029f,0.167f,color,0,14);
                    Puff(0,1.74f,0,0.043f,0.02f,0.043f,band);
                }
                void Brim(float width)
                {
                    Puff(0,1.475f,0,width,0.043f,width*0.94f,coat,0,18);
                    Form(g,0,0,1.486f,0.65f,0.64f,0.206f,coat,18,0.83f);
                    Form(g,0,0,1.498f,0.66f,0.65f,0.07f,trim,18,0.94f);
                }
                void Braids()
                {
                    for(int s=-1;s<=1;s+=2)
                    {
                        for(int i=0;i<3;i++)
                            Puff(s*(0.251f+i*0.018f),1.243f-i*0.101f,-0.132f,0.095f-i*0.01f,0.102f,0.102f,hair);
                        Puff(s*0.296f,0.97f,-0.132f,0.063f,0.045f,0.071f,trim);
                    }
                }
                switch (look)
                {
                    case Look.Smith:
                        Cap(coat,Iron);
                        for(int s=-1;s<=1;s+=2)
                        {
                            Puff(s*0.123f,1.537f,0.321f,0.122f,0.114f,0.068f,trim,0,12);
                            Puff(s*0.123f,1.539f,0.352f,0.091f,0.084f,0.057f,Iron,0,12);
                            Puff(s*0.123f,1.548f,0.373f,0.071f,0.063f,0.045f,Dye(0x6DA9B7));
                            Puff(s*0.123f-0.027f,1.575f,0.416f,0.029f,0.014f,0.012f,white,32);
                        }
                        Puff(-0.021f,1.035f,0.201f,0.101f,0.061f,0.054f,hair);
                        break;
                    case Look.Tomato:
                        Braids();
                        Puff(0,1.543f,-0.032f,0.374f,0.191f,0.37f,coat,0,16);
                        for(int i=0;i<5;i++)
                        {
                            var v=Dir(1.257f*i);
                            Lobe(g,new Vector3(0,1.712f,-0.032f)+0.088f*v,new(0.089f,0.03f,0.088f),trim);
                        }
                        Rod(g,new(0,1.724f,-0.032f),new(-0.038f,1.826f,-0.04f),0.072f,0.045f,trim);
                        Blossom(-0.21f,1.513f,0.262f,white);
                        break;
                    case Look.Wheat:
                        Brim(0.452f);
                        for(int i=0;i<5;i++)
                            Puff(0.255f+i*0.017f,1.56f+i*0.043f,0.214f,0.031f,0.056f,0.026f,Cream,i%2==0 ? 18 : -52);
                        break;
                    case Look.Meadow:
                        Cap(coat,trim);
                        Puff(0,1.298f,-0.335f,0.123f,0.203f,0.146f,hair);
                        Puff(0,1.431f,-0.328f,0.126f,0.053f,0.147f,trim);
                        break;
                    case Look.Clover:
                        Braids();
                        Brim(0.422f);
                        Blossom(-0.239f,1.553f,0.226f,trim);
                        Blossom(-0.306f,1.57f,0.132f,Dye(0xBB8FD2));
                        break;
                    case Look.Honeybee:
                        Puff(0,1.525f,0,0.346f,0.229f,0.343f,coat,0,16);
                        Form(g,0,0,1.466f,0.705f,0.697f,0.065f,trim,18);
                        for (int s=-1;s<=1;s+=2)
                        {
                            Rod(g,new(0.108f*s,1.687f,0),new(0.182f*s,1.815f,0),0.029f,0.027f,trim);
                            Puff(s*0.182f,1.815f,0,0.055f,0.055f,0.055f,trim);
                        }
                        break;
                    case Look.Rancher:
                        Brim(0.49f);
                        Puff(0,1.543f,0.315f,0.056f,0.056f,0.026f,Honey);
                        break;
                    case Look.Berry:
                        Puff(-0.018f,1.555f,0,0.371f,0.174f,0.354f,coat,12,16);
                        for(int s=-1;s<=1;s+=2)
                        {
                            Puff(s*0.259f,1.573f,-0.116f,0.117f,0.134f,0.121f,hair);
                            Puff(s*0.259f,1.559f,0.014f,0.103f,0.044f,0.044f,trim,25*s);
                        }
                        break;
                    case Look.Orchard:
                        Cap(coat,trim);
                        Blossom(0,1.57f,0.334f,white);
                        break;
                    case Look.Mill:
                        Puff(0,1.59f,0,0.323f,0.203f,0.309f,coat,0,16);
                        Form(g,0,0,1.442f,0.685f,0.66f,0.111f,coat,18);
                        Form(g,0,0,1.462f,0.692f,0.668f,0.027f,trim,18);
                        Puff(0,1.806f,0,0.086f,0.084f,0.086f,trim);
                        break;
                    case Look.Uncle:
                        Puff(0,1.478f,0.221f,0.312f,0.032f,0.194f,trim*0.72f,0,16);
                        Puff(0,1.548f,0.035f,0.362f,0.158f,0.375f,trim,0,16);
                        Form(g,0,0.028f,1.442f,0.631f,0.655f,0.056f,trim*0.45f,20,1.04f);
                        Puff(0,1.704f,0.033f,0.044f,0.022f,0.044f,coat);
                        break;
                    case Look.Schoolboy:
                        Puff(0,1.534f,0,0.342f,0.222f,0.329f,trim,0,16);
                        Form(g,0,0,1.459f,0.686f,0.666f,0.059f,trim*0.75f,20);
                        Puff(0,1.467f,0.293f,0.277f,0.035f,0.199f,trim,0,16);
                        Puff(0,1.507f,-0.323f,0.104f,0.032f,0.022f,white);
                        Puff(0,1.757f,0,0.047f,0.027f,0.047f,Honey);
                        Puff(0,1.598f,0.317f,0.074f,0.068f,0.018f,white);
                        Puff(0,1.598f,0.336f,0.035f,0.037f,0.009f,Honey);
                        break;
                    case Look.Granny:
                        Puff(0,1.567f,-0.215f,0.18f,0.097f,0.168f,trim);
                        Puff(0,1.686f,-0.2f,0.202f,0.175f,0.193f,hair,0,14);
                        for(int i=-2;i<=2;i++)
                            Puff(i*0.112f,1.46f,0.224f-0.028f*i*i,0.102f,0.097f,0.086f,hair);
                        Blossom(-0.208f,1.565f,0.153f,trim);
                        Blossom(0.157f,1.646f,-0.32f,trim);
                        break;
                    case Look.Pigtails:
                        for(int s=-1;s<=1;s+=2)
                        {
                            Puff(s*0.336f,1.316f,-0.127f,0.141f,0.194f,0.142f,hair,s*23,12);
                            Puff(s*0.279f,1.457f,-0.075f,0.089f,0.059f,0.092f,trim);
                            Puff(s*0.336f,1.496f,-0.055f,0.092f,0.057f,0.061f,trim,s*29);
                            Puff(s*0.244f,1.539f,-0.055f,0.08f,0.058f,0.064f,trim,-s*58);
                        }
                        break;
                    case Look.Baker:
                        Form(g,0,0,1.45f,0.676f,0.664f,0.164f,trim,20,0.95f);
                        Form(g,0,0,1.474f,0.685f,0.67f,0.026f,coat,20,0.993f);
                        for (int i=0;i<6;i++)
                        {
                            var p=Dir(i*Mathf.PI/3)*0.18f;
                            Puff(p.x,1.672f,p.z,0.202f,0.166f,0.189f,white,0,10);
                        }
                        Puff(0,1.741f,0,0.223f,0.14f,0.226f,white,0,12);
                        break;
                    case Look.Fisher:
                        Form(g,0,0,1.426f,0.852f,0.847f,0.119f,coat,20,0.75f);
                        Form(g,0,0,1.538f,0.649f,0.647f,0.174f,coat,20,0.81f);
                        Form(g,0,0,1.536f,0.662f,0.658f,0.053f,trim,20,0.94f);
                        for (int s=-1;s<=1;s+=2)
                            for(int k=0;k<2;k++) Puff(s*(0.302f-0.008f*k),1.622f,0.063f*k,0.012f,0.017f,0.017f,trim);
                        break;
                    case Look.Florist:
                        for (int s=-1;s<=1;s+=2)
                            for(int i=0;i<3;i++) Puff(s*(0.261f+i*0.021f),1.242f-i*0.104f,-0.081f,0.083f,0.095f,0.083f,hair);
                        Puff(0,1.489f,0,0.504f,0.044f,0.49f,Cream,0,20);
                        Puff(0,1.546f,0,0.329f,0.201f,0.321f,Cream,0,16);
                        Form(g,0,0,1.514f,0.67f,0.658f,0.071f,trim,20,0.98f);
                        Blossom(0.232f,1.586f,0.228f,white);
                        break;
                    case Look.Grandpa:
                        Puff(0,1.54f,-0.04f,0.32f,0.15f,0.314f,hair,0,16);
                        for(int s=-1;s<=1;s+=2)
                            Puff(s*0.235f,1.451f,0,0.099f,0.113f,0.215f,hair,0,12);
                        Puff(-0.05f,1.68f,0,0.109f,0.041f,0.052f,hair,15);
                        break;
                    case Look.Scout:
                        for (int i=0;i<10;i++)
                        {
                            var p=Dir(i*0.628f)*0.254f;
                            Puff(p.x,1.471f,p.z,0.11f,0.12f,0.12f,hair);
                        }
                        Puff(0,1.582f,-0.04f,0.307f,0.169f,0.305f,coat,0,16);
                        Form(g,0,-0.044f,1.559f,0.629f,0.625f,0.052f,white,16,0.995f);
                        Puff(0,1.774f,-0.075f,0.09f,0.089f,0.087f,trim,0,10);
                        break;
                    case Look.Painter:
                        Puff(0,1.267f,-0.113f,0.334f,0.286f,0.229f,hair,0,14);
                        Puff(0.038f,1.568f,-0.028f,0.388f,0.151f,0.362f,trim,-13,16);
                        Puff(0,1.729f,-0.007f,0.033f,0.053f,0.033f,trim,-20);
                        break;

                }
                // Cap geometry was authored in portrait space. Center on the head joint offset.
                for(int i=0;i<g.vertices.Count;i++) g.vertices[i]-=Vector3.up*1.308f;
                g.indices.Reverse();
                var mesh=g.Finish(look.ToString());
                mesh.RecalculateNormals();
                return mesh;
            }
        }
    }
}
