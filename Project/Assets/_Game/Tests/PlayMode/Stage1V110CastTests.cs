#if UNITY_EDITOR
using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CozyMowRanch.Tests
{
    public partial class Stage1V106PlayModeTests
    {
        [UnityTest]
        public IEnumerator CastComparison()
        {
            Isolation.SetValue(null,true);
            yield return SceneManager.LoadSceneAsync("Stage1_Ranch",LoadSceneMode.Single);
            yield return null;
            object gm = UnityEngine.Object.FindObjectOfType(Game("RanchGameManager"));
            var game = Read(gm,"V10");
            var bindings = Read(gm,"Bindings");
            var hero = (Transform)Read(bindings,"playerFootVisual");
            Call(game,"SpawnWorker",0,100f,0f);
            Call(game,"SpawnCustomer");
            yield return null;
            var args=Environment.GetCommandLineArgs();
            int folder=Array.IndexOf(args,"-testResults");
            string output=folder<0 ? Application.temporaryCachePath : Path.GetDirectoryName(args[folder+1]);
            var grass = Read(bindings,"grassSystem");
            var go = new GameObject("Cast review");
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(Camera.main);
            cam.enabled = false;
            void Shot(string name, Vector3 focus, float width, float pitch, float yaw, int w, int h)
            {
                var rt = RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
                var tex = new Texture2D(w,h,TextureFormat.RGB24,false);
                var prev = RenderTexture.active;
                try
                {
                    cam.targetTexture = rt;
                    cam.aspect = (float)w/h;
                    cam.transform.rotation = Quaternion.Euler(pitch,yaw,0);
                    cam.transform.position = focus - cam.transform.forward * width / (2*cam.aspect*Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*0.5f));
                    cam.farClipPlane = 400;
                    Call(grass,"DrawAllBatches",cam);
                    cam.Render();
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0,0,w,h),0,0);
                    File.WriteAllBytes(Path.Combine(output,name+".png"),tex.EncodeToPNG());
                }
                finally
                {
                    RenderTexture.active = prev;
                    cam.targetTexture = null;
                    RenderTexture.ReleaseTemporary(rt);
                    UnityEngine.Object.Destroy(tex);
                }
            }

            var visitors=(IList)Read(game,"Customers");
            for (int i=visitors.Count;i<8;i++) Call(game,"SpawnCustomer");
            for (int i=0;i<85;i++) Call(game,"TickCustomers",0.08f);
            var head=(Vector3)Call(game,"GetShopQueueHeadPosition");
            var player=(Transform)Read(bindings,"playerRoot");
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-castReview") >= 0)
            {
                ((Behaviour)gm).enabled=false;
                Call(gm,"TeleportPlayer",head + new Vector3(0,0,-2.16f));
                player.rotation=Quaternion.identity;
                foreach(var c in visitors)
                    ((Transform)Read(c,"visual")).GetComponentInChildren<SkinnedMeshRenderer>().updateWhenOffscreen=true;
                yield return null;
                yield return null;
                Shot("Market",head+new Vector3(0,0.56f,-1.57f),7.8f,45,0,720,900);
            }
            for (int i=1;i<8;i++) Call(game,"SpawnWorker",i%3,100f,0f);
            for (int i=visitors.Count;i<10;i++) Call(game,"SpawnCustomer");
            var team = new Transform[10];
            var line = new Transform[10];
            team[0]=(Transform)Read(game,"_scytheNpcVisual");
            team[1]=(Transform)Read(game,"_rescueNpcVisual");
            var staff=(IList)Read(game,"Workers");
            for(int i=0;i<8;i++) team[i+2]=(Transform)Read(staff[i],"visual");
            foreach(var v in visitors) line[(int)Read(v,"look")]=(Transform)Read(v,"visual");
            var body = hero.GetComponentInChildren<SkinnedMeshRenderer>();
            var outfits = new System.Collections.Generic.HashSet<Color>();
            var colors = new MaterialPropertyBlock();
            var shared = team[0].GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial;
            foreach (var group in new[]{team,line})
            foreach (var t in group)
            {
                var sk=t.GetComponentInChildren<SkinnedMeshRenderer>();
                Assert.AreSame(body.sharedMesh,sk.sharedMesh);
                Assert.AreSame(body.sharedMaterial.mainTexture,sk.sharedMaterial.mainTexture);
                Assert.AreEqual(body.transform.lossyScale.y,sk.transform.lossyScale.y,0.001f);
                Assert.AreSame(shared,sk.sharedMaterial);
                sk.GetPropertyBlock(colors);
                Assert.IsTrue(outfits.Add(colors.GetColor("_Denim")));
                Assert.False(body.sharedMaterial.IsKeywordEnabled("_TOWN_OUTFIT"));
                Assert.IsTrue(sk.sharedMaterial.IsKeywordEnabled("_TOWN_OUTFIT"));
                var bone=t.GetComponentInChildren<Animator>().GetBoneTransform(HumanBodyBones.Head);
                Assert.IsTrue(Array.Exists(bone.GetComponentsInChildren<MeshFilter>(),item=>item.name.StartsWith("Hat_")));
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(),"-castReview") < 0)
            {
                UnityEngine.Object.Destroy(go);
                yield break;
            }
            void Place(Transform t,float x,float z,float yaw)
            {
                t.gameObject.SetActive(true);
                t.SetPositionAndRotation(new Vector3(x,0.04f,z),Quaternion.Euler(0,yaw,0));
                t.GetComponentInChildren<SkinnedMeshRenderer>().updateWhenOffscreen=true;
                t.GetComponentInChildren<Animator>().cullingMode=AnimatorCullingMode.AlwaysAnimate;
            }
            foreach (var group in new[]{team,line}) foreach(var t in group) t.gameObject.SetActive(false);
            var five=new[]{hero,team[0],team[1],team[2],line[7]};
            for(int i=0;i<five.Length;i++) Place(five[i],(i-2)*1.08f,-50,180);
            yield return null;
            yield return null;
            Shot("After",new Vector3(0,0.82f,-50),5.85f,14,0,1350,640);
            foreach (var group in new[]{team,line})
            {
                foreach(var t in five) t.gameObject.SetActive(false);
                for(int i=0;i<10;i++) Place(group[i],(i%5-2)*0.93f,-51+(i<5 ? -1.59f : 1.59f),180+6*(i%5-2));
                Place(hero,5,-45,180);
                yield return null;
                yield return null;
                Shot(group==team ? "Team" : "Visitors",new Vector3(0,0.68f,-51),5.54f,28,0,1360,885);
                foreach (var t in group) t.gameObject.SetActive(false);
            }
            var faces=new[]{line[0],line[2],hero,team[0],team[1]};
            for(int i=0;i<faces.Length;i++) Place(faces[i],(i-2)*0.825f,-50,180);
            yield return null;
            yield return null;
            Shot("Portrait",new Vector3(0,0.67f,-50),4.29f,17,0,1350,560);
            for(int i=0;i<faces.Length;i++) faces[i].gameObject.SetActive(false);
            var work=new[]{team[0],team[1],team[2],team[3],team[4]};
            for(int i=0;i<work.Length;i++) Place(work[i],(i-2)*0.83f,-50,0);
            yield return null;
            yield return null;
            Shot("Details",new Vector3(0,0.67f,-50),4.54f,26,0,1350,570);
            if (Array.IndexOf(args,"-castFilm")>=0)
            {
                Directory.CreateDirectory(Path.Combine(output,"frames"));
                float oldCapture=Time.captureDeltaTime;
                const float dt=1f/24;
                int frame=0;
                // Automatic rendering keeps LateUpdate hand props and animated skin in the same frame.
                var filmRt=RenderTexture.GetTemporary(960,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
                var filmTex=new Texture2D(960,720,TextureFormat.RGB24,false);
                var prevRt=RenderTexture.active;
                cam.targetTexture=filmRt;
                cam.aspect=4f/3;
                cam.enabled=true;
                void Aim(Vector3 point,float width,float angle,float yaw)
                {
                    cam.transform.rotation=Quaternion.Euler(angle,yaw,0);
                    cam.transform.position=point-cam.transform.forward*width/(2*cam.aspect*Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*0.5f));
                    Call(grass,"DrawAllBatches",cam);
                }
                void Capture()
                {
                    RenderTexture.active=filmRt;
                    filmTex.ReadPixels(new Rect(0,0,960,720),0,0);
                    File.WriteAllBytes(Path.Combine(output,$"frames/{frame++:D3}.png"),filmTex.EncodeToPNG());
                    RenderTexture.active=prevRt;
                }
                object Motion(Transform t) => t.GetComponentInChildren(Game("CozyMeshyPlayerMotion"));
                object Action(string name) => Enum.Parse(Game("FarmAction"),name);
                try
                {
                    Time.captureDeltaTime=dt;
                    // A short costume turn with the normal locomotion controller.
                    for(int j=0;j<84;j++)
                    {
                        float t=j/83f;
                        for(int i=0;i<work.Length;i++)
                        {
                            float turn=Mathf.SmoothStep(0,1,(t-0.16f-0.04f*i)*3.4f);
                            float walk=Mathf.SmoothStep(0,1,(t-0.51f-0.02f*i)*2.9f);
                            var actor=work[i];
                            actor.position=new Vector3((i-2)*0.844f,0.04f,-50-1.24f*walk);
                            actor.rotation=Quaternion.Euler(0,180*turn,0);
                        }
                        Aim(new Vector3(0,0.69f,-50-1.24f*Mathf.SmoothStep(0,1,(t-0.55f)*2.9f)),
                            4.99f,Mathf.Lerp(32,18,t),-8+15*t);
                        yield return null;
                        Capture();
                    }
                    foreach(var t in work) t.gameObject.SetActive(false);
                    Place(team[1],-0.73f,-50,146);
                    Place(team[2],0.8f,-50.2f,151);
                    var helper=Motion(team[1]);
                    var worker=Motion(team[2]);
                    yield return null;
                    yield return null;
                    for(int j=0;j<72;j++)
                    {
                        if (j==6 || j==26 || j==46) Assert.IsTrue((bool)Call(helper,"PlayFarmAction",Action("Water")));
                        if (j==12 || j==27 || j==42 || j==57) Assert.IsTrue((bool)Call(worker,"PlayFarmAction",Action("Reap")));
                        Call(game,"TickWaterParticles",dt);
                        Aim(new Vector3(0.14f,0.664f,-50.3f),3.33f,22,13-j*0.25f);
                        yield return null;
                        Capture();
                    }
                    team[1].gameObject.SetActive(false);
                    team[2].gameObject.SetActive(false);
                    // Restore the original eight shoppers and let both lanes check out in simulation.
                    while(visitors.Count>8) visitors.RemoveAt(visitors.Count-1);
                    foreach(var customer in visitors)
                    {
                        var p=(Vector3)Read(customer,"position");
                        Place((Transform)Read(customer,"visual"),p.x,p.z,0);
                    }
                    Place(hero,0,head.z-2.16f,0);
                    Put(game,"_customerSpawnTimer",60f);
                    var stock=(int[])Read(((IList)Read(game,"Shelves"))[0],"items");
                    yield return null;
                    yield return null;
                    for(int j=0;j<96;j++)
                    {
                        if(j==10) stock[(int)Read(visitors[0],"wantResource")]=1;
                        Call(game,"TickCustomers",dt);
                        Call(game,"TickFlights",dt);
                        Aim(head+new Vector3(0,0.51f,-1.98f),7.45f,45,9-j*0.17f);
                        yield return null;
                        Capture();
                    }
                }
                finally
                {
                    Time.captureDeltaTime=oldCapture;
                    cam.enabled=false;
                    RenderTexture.active=prevRt;
                    cam.targetTexture=null;
                    RenderTexture.ReleaseTemporary(filmRt);
                    UnityEngine.Object.Destroy(filmTex);
                }
            }
            UnityEngine.Object.Destroy(go);
        }
    }
}
#endif
