using System;
using System.Collections;
using System.Collections.Generic;
using HutongGames.PlayMaker;
using UnityEngine;

namespace CardPayments
{
    /// <summary>
    /// カード払いのあと、レジが商品を出し終えるまでを見張る (不具合の報告を調べるため)。
    /// output_log.txt に書くのは商品が足りなかったときだけ。設定をオンにすると、毎回 1 行残す。
    /// 見るだけで、ゲームの処理には手を出さない。
    /// </summary>
    internal sealed class DeliveryLog
    {
        private const float MaxSeconds = 60f;
        private const string SpawnersPath = "Spawner/CreateItemsSeparate", BagsPath = "Spawner/CreateBagStore";

        /// <summary>支払いから商品を出し終えるまでにレジが通るステート。ここから出たら完了とみなす。</summary>
        private static readonly string[] Delivering =
        {
            "Check money", "Check achi", "2500mk Achi", "Purchase", "Spawn bag",
            "Next product", "Check if separate", "Delay", "Spawn", "Reset purchase",
        };

        private readonly string site;
        private readonly PlayMakerFSM till;
        private readonly List<string> states = new List<string>();
        private bool active;
        private float amount, startedAt;
        private int large, small, inBag, foreign, largeCreatedBefore, bagsBefore;
        private string cart;

        // 名前で探す処理は重いので、最初の支払いのときに 1 回だけ探して使い回す
        private IList separates;
        private readonly List<string> spawnerNames = new List<string>();
        private readonly List<FsmInt> largeCounters = new List<FsmInt>();
        private FsmInt bagCounter;
        private FsmGameObject newBag;

        public DeliveryLog(string site, PlayMakerFSM till)
        {
            this.site = site;
            this.till = till;
        }

        /// <summary>引き落としの瞬間に呼ぶ。かごの中身は、レジが商品を出し終えたときに消される。</summary>
        public void Begin(float charged)
        {
            Guard(delegate
            {
                active = false;
                GameObject inventory = till.FsmVariables.GetFsmGameObject("Inventory").Value;
                FindCounters();
                separates = Array(inventory, "Separates");
                List<string> names = new List<string>();
                large = small = inBag = foreign = 0;
                foreach (DictionaryEntry item in Table(inventory, "Carried"))
                {
                    int count = Convert.ToInt32(item.Value);
                    if (count <= 0)
                        continue;
                    names.Add(item.Key + " x" + count);
                    if (!separates.Contains(item.Key))
                        small += count;
                    else if (spawnerNames.Contains((string)item.Key))
                        large += count;
                    else
                        foreign += count;
                }
                cart = names.Count == 0 ? "no game items" : string.Join(", ", names.ToArray());
                largeCreatedBefore = LargeCreated();
                bagsBefore = bagCounter.Value;
                amount = charged;
                startedAt = Time.realtimeSinceStartup;
                states.Clear();
                active = true;
            });
        }

        public void Tick()
        {
            if (!active)
                return;
            Guard(delegate
            {
                string state = till.ActiveStateName;
                if (states.Count == 0 || states[states.Count - 1] != state)
                    states.Add(state);
                if (inBag < small)
                    inBag = Math.Max(inBag, BagContents()); // すぐに袋から出されても数え落とさない
                float seconds = Time.realtimeSinceStartup - startedAt;
                if (System.Array.IndexOf(Delivering, state) >= 0 && seconds < MaxSeconds)
                    return;
                active = false;
                int largeCreated = LargeCreated() - largeCreatedBefore, bags = bagCounter.Value - bagsBefore;
                if (Options.LogPayments || !IsComplete(large, largeCreated, small, bags, inBag))
                    Debug.Log(Describe(site, amount, cart, large, largeCreated, small, bags, inBag, foreign, states, seconds, Time.timeScale));
            });
        }

        internal static bool IsComplete(int large, int largeCreated, int small, int bags, int inBag)
        {
            return largeCreated >= large && (small == 0 || bags > 0 && inBag >= small);
        }

        internal static string Describe(string site, float amount, string cart, int large, int largeCreated,
            int small, int bags, int inBag, int foreign, List<string> states, float seconds, float timeScale)
        {
            return "[Card Payments] " + site + ": paid " + Bank.FormatAmount(amount) + " MK (" + cart + "). "
                + (IsComplete(large, largeCreated, small, bags, inBag) ? "All items delivered" : "ITEMS MISSING")
                + ": large " + largeCreated + "/" + large + ", bag " + (small == 0 ? "not needed" : inBag + "/" + small)
                + (foreign == 0 ? "" : ", from other mods " + foreign + " (not checked)")
                + ", " + seconds.ToString("0.0") + " s, till: " + string.Join(" > ", states.ToArray())
                + (timeScale == 1f ? "" : ", time scale " + timeScale) + ".";
        }

        /// <summary>
        /// 商品と袋の生成役を探す。大きい商品の一覧に自分の商品を足す MOD は、レジの処理に割り込んで自分で出すので、
        /// 生成役のない商品は、出たかどうかをここからは数えられない。
        /// </summary>
        private void FindCounters()
        {
            if (newBag != null)
                return;
            spawnerNames.Clear();
            largeCounters.Clear();
            Transform spawners = SceneLookup.Find(SpawnersPath);
            // エンジンオイルだけは子オブジェクトが作る
            foreach (PlayMakerFSM fsm in spawners.GetComponentsInChildren<PlayMakerFSM>(true))
            {
                if (fsm.transform == spawners)
                    spawnerNames.Add(fsm.FsmName);
                FsmInt number = fsm.FsmVariables.FindFsmInt("ObjectNumberInt");
                if (number != null)
                    largeCounters.Add(number);
            }
            FsmVariables bags = SceneLookup.FindFsm(SceneLookup.Find(BagsPath), "ShoppingBag").FsmVariables;
            bagCounter = bags.GetFsmInt("ObjectNumberInt");
            newBag = bags.GetFsmGameObject("New");
        }

        /// <summary>生成役がこれまでに作った、大きい商品の数の合計。</summary>
        private int LargeCreated()
        {
            int total = 0;
            foreach (FsmInt counter in largeCounters)
                total += counter.Value;
            return total;
        }

        /// <summary>今回の袋に入った、大きい商品以外の数。</summary>
        private int BagContents()
        {
            if (bagCounter.Value == bagsBefore)
                return 0;
            GameObject bag = newBag.Value;
            if (bag == null)
                return 0; // もう全部出して捨てられた
            IList keys = Array(bag, "Keys"), values = Array(bag, "Values");
            if (keys == null || values == null)
                return 0; // 作られた直後で、まだ中身の用意ができていない
            int total = 0;
            for (int i = 0; i < keys.Count && i < values.Count; i++)
            {
                if (!separates.Contains(keys[i]))
                    total += Convert.ToInt32(values[i]);
            }
            return total;
        }

        private static IDictionary Table(GameObject owner, string reference)
        {
            foreach (PlayMakerHashTableProxy proxy in owner.GetComponents<PlayMakerHashTableProxy>())
            {
                if (proxy.referenceName == reference)
                    return proxy.hashTable;
            }
            throw new Exception("table " + reference);
        }

        private static IList Array(GameObject owner, string reference)
        {
            foreach (PlayMakerArrayListProxy proxy in owner.GetComponents<PlayMakerArrayListProxy>())
            {
                if (proxy.referenceName == reference)
                    return proxy.arrayList;
            }
            throw new Exception("list " + reference);
        }

        /// <summary>記録に失敗しても支払いには影響させない。</summary>
        private void Guard(Action action)
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                active = false;
                if (Options.LogPayments)
                    Debug.Log("[Card Payments] " + site + ": delivery check failed (" + e.Message + ")");
            }
        }
    }
}
