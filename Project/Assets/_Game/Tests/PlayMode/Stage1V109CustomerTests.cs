#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace CozyMowRanch.Tests
{
    public partial class Stage1V106PlayModeTests
    {
        [UnityTest]
        public IEnumerator MarketCheckoutMotion()
        {
            Isolation.SetValue(null, true);
            yield return SceneManager.LoadSceneAsync("Stage1_Ranch", LoadSceneMode.Single);
            yield return null;
            object gm = UnityEngine.Object.FindObjectOfType(Game("RanchGameManager"));
            var game = Read(gm, "V10");
            var customers = (IList)Read(game, "Customers");
            if (customers.Count == 0) Call(game, "SpawnCustomer");
            var first = customers[0];
            Put(game,"_customerSpawnTimer",60f);
            var items = (int[])Read(((IList)Read(game,"Shelves"))[0],"items");
            items[(int)Read(first,"wantResource")] = 1;
            for (int i=0;i<140 && (float)Read(first,"cheerTimer")==0;i++) Call(game,"TickCustomers",0.05f);
            Assert.AreEqual(1,Read(first,"bought"));
            Assert.AreEqual("Leaving",Read(first,"state"));
            var root = (Transform)Read(first,"visual");
            Call(game,"TickCustomers",0.09f);
            Assert.Greater(root.position.y, ((Vector3)Read(first,"position")).y + 0.1f);
            Assert.IsTrue((bool)Read(Read(first,"motion"),"_carrying"));
            for (int i=0;i<140;i++) Call(game,"TickCustomers",0.08f);
            Assert.IsFalse(customers.Contains(first));
            yield return null;
            Assert.IsTrue(root == null);
        }

        [UnityTest]
        public IEnumerator MarketCustomers()
        {
            Isolation.SetValue(null, true);
            yield return SceneManager.LoadSceneAsync("Stage1_Ranch", LoadSceneMode.Single);
            yield return null;
            object gm = UnityEngine.Object.FindObjectOfType(Game("RanchGameManager"));
            var game = Read(gm, "V10");
            var customers = (IList)Read(game, "Customers");
            for (int i = customers.Count; i < 8; i++) Call(game, "SpawnCustomer");
            Assert.AreEqual(8, customers.Count);
            var seen = new HashSet<int>();
            var hero = ((Transform)Read(Read(gm,"Bindings"),"playerFootVisual")).GetComponentInChildren<SkinnedMeshRenderer>(true);
            for (int i=0;i<customers.Count;i++)
            {
                Assert.IsTrue(seen.Add((int)Read(customers[i],"look")));
                Assert.AreEqual(i%2,Read(customers[i],"queueLane"));
                Assert.AreEqual(i==4,Read(customers[i],"isVip"));
                var root = (Transform)Read(customers[i],"visual");
                var model = root.GetComponentInChildren<SkinnedMeshRenderer>();
                Assert.AreSame(hero.sharedMesh,model.sharedMesh);
                Assert.AreEqual(hero.transform.lossyScale.y,model.transform.lossyScale.y,0.001f);
                Assert.IsNotNull(Read(customers[i],"motion"));
                Assert.IsTrue(root.GetComponentInChildren<Animator>().isHuman);
            }
            for(int i=0;i<75;i++) Call(game,"TickCustomers",0.08f);
            Assert.AreEqual(8,customers.Count);
        }
    }
}
#endif
