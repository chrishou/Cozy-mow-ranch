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
        const string PreviewDir = "../verification/V107/";

        [UnityTest]
        public IEnumerator CharacterAndWorld()
        {
            Isolation.SetValue(null, true);
            yield return SceneManager.LoadSceneAsync("Stage1_Ranch", LoadSceneMode.Single);
            yield return null;
            object gm = UnityEngine.Object.FindObjectOfType(Game("RanchGameManager"));
            var bindings = Read(gm, "Bindings");
            var foot = (Transform)Read(bindings, "playerFootVisual");
            var anim = foot.GetComponentInChildren<Animator>();
            var motion = foot.GetComponentInChildren(Game("CozyMeshyPlayerMotion"));
            Assert.IsNotNull(motion);
            Assert.IsNotNull(anim);
            object game = Read(gm,"V10");
            Assert.AreSame(motion,Read(game,"_farmMotion"));
            Assert.IsTrue(anim.isHuman);
            object Action(string key) => Enum.Parse(Game("FarmAction"),key);
            var hand = anim.GetBoneTransform(HumanBodyBones.RightHand);
            var drawer = (Transform)Read(bindings,"playerBackDrawerRoot");
            Bounds crate = (Bounds)Call(game,"GetBackCrateLocalBounds");
            Assert.Less(crate.max.y,0.42f);
            int tomato = (int)Enum.Parse(Game("RanchV10Resource"),"Tomato");
            void LoadCrate(int count)
            {
                ((int[])Read(game,"Bag"))[tomato] = count;
                Call(game,"SyncPlayerBackStackVisuals",true);
            }
            LoadCrate(4);
            var items = (IList)Read(game,"_backStackVisuals");
            Assert.AreEqual(4,items.Count);
            foreach (Transform item in items)
            {
                var box = item.GetComponentInChildren<Renderer>().bounds;
                float height = drawer.InverseTransformPoint(box.center).y;
                Assert.That(height, Is.InRange(crate.max.y-0.12f,crate.max.y+0.10f));
            }
            LoadCrate(0);
            var start = foot.position;
            void Step(float delta)
            {
                anim.Update(delta);
                Call(motion,"TickFarmPose",delta);
                Call(game,"TickWaterParticles",delta);
                Call(game,"TickSeedParticles",delta);
            }
            for (int i=0; i<8; i++)
            {
                Call(motion,"PlayFarmAction",Action("Pick"));
                Step(0.04f);
            }
            var grip = (Transform)Read(motion,"_prop");
            Assert.Greater((float)Read(motion,"_elapsed"),0.30f);
            Assert.Less(Vector3.Distance(hand.position,grip.position),0.06f);
            Assert.Less(Vector3.Distance(start,foot.position),0.001f);
            Step(0.20f);
            Assert.IsFalse(grip.gameObject.activeSelf);
            foreach (string key in new[]{"Reap","Axe","Feed"})
            {
                Call(motion,"PlayFarmAction",Action(key));
                Step(0.15f);
                Assert.AreEqual(key!="Feed",grip.gameObject.activeSelf);
                Step(0.35f);
                Assert.IsFalse(grip.gameObject.activeSelf);
            }
            foreach (string key in new[]{"Sow","Water"})
            {
                string cursor = key=="Sow" ? "_seedCursor" : "_waterCursor";
                object previous = Read(game,cursor);
                Call(motion,"PlayFarmAction",Action(key));
                Step(0.05f);
                Assert.AreEqual(previous,Read(game,cursor));
                Step(0.21f);
                Assert.AreNotEqual(previous,Read(game,cursor));
                Step(0.32f);
            }
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-ranchPreview") < 0 ||
                SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) yield break;
            Directory.CreateDirectory(PreviewDir);
            var go = new GameObject("Ranch Art Review");
            Camera cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.CopyFrom(Camera.main);
            cam.enabled = false;
            var rt = RenderTexture.GetTemporary(640, 800, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, 4);
            var tex = new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            var active = RenderTexture.active;
            cam.targetTexture = rt;
            cam.aspect = 0.8f;
            void Aim(Vector3 focus, float pitch, float yaw, float width)
            {
                cam.transform.rotation = Quaternion.Euler(pitch, yaw, 0);
                cam.transform.position = focus - cam.transform.forward * (width / (2f * cam.aspect * Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*0.5f)));
            }
            void Shot(string name, Vector3 focus, float pitch, float yaw, float width)
            {
                Aim(focus,pitch,yaw,width);
                Call(Read(bindings,"grassSystem"),"DrawAllBatches",cam);
                cam.Render();
                Save(name);
            }
            void Save(string name)
            {
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                tex.Apply();
                File.WriteAllBytes(PreviewDir+name+".png",tex.EncodeToPNG());
                RenderTexture.active = active;
            }
            float oldCapture = Time.captureDeltaTime;
            try
            {
                var meadow = Read(Read(bindings,"grassSystem"),"_meadow");
                Assert.IsNotNull(meadow);
                Debug.Log($"Meadow triangles {Read(meadow,"Triangles")}");
                Assert.Less(((Mesh)Read(meadow,"foliage")).vertexCount,65535);
                Shot("Square",new Vector3(-3f,0,-39.6f),48,0,17f);
                Shot("Garden",new Vector3(-11,0,-31f),49,0,20f);
                Shot("River",new Vector3(-10,0,-3),48,0,22);
                Shot("Chicken",new Vector3(15,0,-32),48,0,17);
                Shot("Barn",new Vector3(-25,0,27),48,0,23);
                void Face(float yaw) => gm.GetType().GetProperty("PlayerYawDeg",Flags).SetValue(gm,yaw);
                Time.captureDeltaTime = 1f/24;
                var center = new Vector3(-0.44f,0.04f,-37.32f);
                Call(gm,"TeleportPlayer",center);
                var arrow = (Transform)Read(bindings,"questGuideArrow");
                if (arrow != null)
                    foreach (var render in arrow.GetComponentsInChildren<Renderer>(true)) render.enabled = false;
                yield return null;
                var focus = center + Vector3.up*0.71f;
                bool film = Array.IndexOf(Environment.GetCommandLineArgs(), "-ranchFilm") >= 0;
                int frame = 0;
                // Automatic camera rendering includes the current frame's skinned mesh update.
                cam.enabled = true;
                void Capture()
                {
                    if (film) Save($"Frame{frame:D3}");
                    frame++;
                }
                string[] actions = {"Reap","Pick","Axe","Sow","Water"};
                for (int i=0;i<actions.Length;i++)
                {
                    for (int j=0;j<32;j++)
                    {
                        if (j==4 || j==17) Call(motion,"PlayFarmAction",Action(actions[i]));
                        Face(143);
                        Aim(focus,23,18-frame*0.16f,2.92f);
                        yield return null;
                        if (i==0 && j==2) Save("Hero");
                        if (j==(i==0 ? 7 : 10)) Save(actions[i]);
                        Capture();
                    }
                }
                LoadCrate(4);
                for (int j=0;j<48;j++)
                {
                    Vector3 pos = center + Vector3.forward*(j*0.094f);
                    Call(gm,"TeleportPlayer",pos);
                    Face(Mathf.SmoothStep(143,0,j/10f));
                    Aim(pos+Vector3.up*0.69f,23,Mathf.SmoothStep(-7,-37,j/40f),2.92f+j*0.013f);
                    yield return null;
                    if (j==30) Save("Carry");
                    Capture();
                }
            }
            finally
            {
                Time.captureDeltaTime = oldCapture;
                RenderTexture.active = active;
                cam.enabled = false;
                cam.targetTexture = null;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.Destroy(tex);
                UnityEngine.Object.Destroy(go);
            }
        }
    }
}
#endif
