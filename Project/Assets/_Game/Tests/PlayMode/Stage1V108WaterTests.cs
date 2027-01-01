#if UNITY_EDITOR
using System.IO;
using UnityEngine;
using NUnit.Framework;

namespace CozyMowRanch.Tests
{
    public partial class Stage1V106PlayModeTests
    {
        static System.Collections.IEnumerator ReviewWater(object bindings)
        {
            var grass = Read(bindings,"grassSystem");
            var go = new GameObject("Water study");
            var cam = go.AddComponent<Camera>();
            cam.CopyFrom(Camera.main);
            cam.enabled=false;
            var rt = RenderTexture.GetTemporary(720,900,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
            var tex=new Texture2D(720,900,TextureFormat.RGB24,false);
            var prev=RenderTexture.active;
            cam.targetTexture=rt;
            cam.aspect=0.8f;
            void Aim(float x,float z,float width,float pitch,float yaw)
            {
                cam.transform.rotation=Quaternion.Euler(pitch,yaw,0);
                cam.transform.position=new Vector3(x,0,z)-cam.transform.forward*width/(1.6f*Mathf.Tan(cam.fieldOfView*Mathf.Deg2Rad*0.5f));
                if (cam.orthographic) cam.transform.position=Vector3.up*100;
                cam.farClipPlane=400;
            }
            void Shot(string name,float x,float z,float width,float pitch=48,float yaw=0)
            {
                Aim(x,z,width,pitch,yaw);
                Call(grass,"DrawAllBatches",cam);
                cam.Render();
                Save(name);
            }
            void Save(string name)
            {
                RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,720,900),0,0);
                File.WriteAllBytes("../verification/V108/"+name+".png",tex.EncodeToPNG());
                RenderTexture.active=prev;
            }
            float oldCapture=Time.captureDeltaTime;
            try
            {
                var meadow=Read(grass,"_meadow");
                Assert.IsNotNull(meadow);
                Assert.False(((Renderer)Read(meadow,"oldCreek")).enabled);
                Assert.False(((Renderer)Read(meadow,"oldBanks")).enabled);
                Assert.AreEqual(3,((GameObject)Read(meadow,"pondBounds")).transform.childCount);
                foreach(string mesh in new[]{"shoreMesh","waterMesh","foliage"})
                {
                    Mesh model=(Mesh)Read(meadow,mesh);
                    Debug.Log($"COUNT {mesh} {model.vertexCount} vertices {model.GetIndexCount(0)/3} tris");
                    Assert.Less(model.vertexCount,65535);
                }
                foreach(string section in new[]{"fringes","willows"})
                {
                    Mesh[] parts=(Mesh[])Read(meadow,section);
                    Assert.AreEqual(7,parts.Length);
                    foreach(var model in parts) Assert.That(model.vertexCount,Is.InRange(1,65534));
                }
                foreach(string legacy in new[]{"20_V103_RoadsideDetails","18_V103_Polish_Grounding","LowPolyClouds_Sky"})
                    Assert.IsNull(GameObject.Find(legacy));
                Assert.NotNull(GameObject.Find("Harvest kitchen"));
                Assert.NotNull(GameObject.Find("Coop planters"));
                Physics.SyncTransforms();
                var bounds=(GameObject)Read(meadow,"pondBounds");
                var controller=((Transform)Read(bindings,"playerRoot")).GetComponent<CharacterController>();
                Assert.IsNotNull(controller);
                Vector3 original=controller.transform.position;
                try
                {
                    var ponds=bounds.GetComponentsInChildren<MeshCollider>();
                    Assert.AreEqual(3,ponds.Length);
                    foreach(var pond in ponds)
                    {
                        Vector3 p=pond.transform.position;
                        Assert.IsTrue(pond.convex);
                        foreach(Vector3 outward in new[]{Vector3.right, Vector3.left, Vector3.forward, Vector3.back})
                        {
                            Ray ray=new Ray(p+outward*8+Vector3.up*0.5f,-outward);
                            Assert.IsTrue(pond.Raycast(ray,out var hit,8));
                            controller.enabled=false;
                            controller.transform.position=hit.point+outward*1.2f-Vector3.up*0.55f;
                            controller.enabled=true;
                            for(int i=0;i<18;i++) controller.Move(-outward*0.15f);
                            Assert.Greater(Vector3.Dot(controller.transform.position-hit.point,hit.normal),-0.05f,pond.name);
                        }
                    }
                    controller.enabled=false;
                    controller.transform.position=new Vector3(-11,0.04f,-3.55f);
                    controller.enabled=true;
                    for(int i=0;i<52;i++) controller.Move(Vector3.forward*0.15f);
                    Assert.Greater(controller.transform.position.z,3.1f,"Bridge route");
                }
                finally
                {
                    controller.enabled=false;
                    controller.transform.position=original;
                    controller.enabled=true;
                }
                cam.orthographic=true;
                cam.orthographicSize=75;
                Shot("Map",0,0,118,90);
                cam.orthographic=false;
                Shot("Bridge",-11,-0.6f,17);
                Shot("Bend",1,-1,19);
                Shot("Coop",16,-30,14);
                Shot("Village",0,-13,29);
                Shot("East",31,-1,21);
                Shot("Pond",-25.8f,-35.6f,13.5f,42,15);
                Shot("Spring",6,-27,10,46,-18);
                Shot("Hens",16.8f,-30.3f,6.4f,28,18);
                Shot("Cafe",0,-14.9f,10.5f,35,12);
                Shot("North",35,26.5f,16,39,10);
                Shot("West",-25,-36,18);
                Shot("Mill",-10,-12,17);
                Shot("Market",0,-39,19);
                if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-waterFilm")>=0)
                {
                    Time.captureDeltaTime=1f/24;
                    cam.enabled=true;
                    for(int frame=0;frame<288;frame++)
                    {
                        float u=(frame%96)/95f;
                        if(frame<96) Aim(-12+u*2,0,15,41,-26+u*24);
                        else if(frame<192) Aim(-25.8f,-35.6f,13.6f-u,39,24-u*26);
                        else Aim(16.7f,-30,7.6f,32,12-22*u);
                        yield return null;
                        Save($"Frame{frame:D3}");
                    }
                }
            }
            finally
            {
                RenderTexture.active=prev;
                Time.captureDeltaTime=oldCapture;
                cam.enabled=false;
                cam.targetTexture=null;
                RenderTexture.ReleaseTemporary(rt);
                Object.Destroy(tex);
                Object.Destroy(go);
            }
        }
    }
}
#endif
