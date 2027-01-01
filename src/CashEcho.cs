using HutongGames.PlayMaker;
using UnityEngine;

namespace CardPayments
{
    /// <summary>
    /// カード払いの直前に所持金へ代金分を上乗せし、引き落としと同時に元の額へ戻す。
    /// レジで商品を売る MOD には「合計が 0 になったとき所持金が減ったか」で支払いを見分けるものがあり、
    /// 口座だけから引くと未払い扱いになって、代金を払ったのに商品が渡されないため。
    /// 画面の所持金表示は元の額のまま見せる。
    /// 先に減らすのではなく先に増やすので、手持ちが足りなくても所持金がマイナスになることはない。
    /// </summary>
    internal sealed class CashEcho : MonoBehaviour
    {
        /// <summary>引き落としまで間がある店でも、上乗せしたままにしない上限 (秒)。支払いを始めてから数える。</summary>
        private const float MaxSeconds = 1f;

        private static FsmFloat cash;
        private static float original, raised, extra, expires;
        private static int raisedFrame;
        private static HudMask mask;

        /// <summary>上乗せを始めたときと戻したときに呼ばれる。</summary>
        public static event System.Action Changed;

        /// <summary>ゲームの読み込みごとに 1 回呼ぶ。端末は LOD で止まることがあるので、期限は専用のオブジェクトで見る。</summary>
        public static void Init()
        {
            cash = null;
            Changed = null; // 前に読み込んだゲームの店は、もうない
            mask = new HudMask(FindHud());
            new GameObject("CardPaymentsCashEcho").AddComponent<CashEcho>();
        }

        private static TextMesh FindHud()
        {
            try
            {
                return SceneLookup.Find("GUI/HUD/Money/HUDValue").GetComponent<TextMesh>();
            }
            catch (System.Exception)
            {
                return null; // 表示が一瞬変わるだけで、支払いには影響しない
            }
        }

        public static void Raise(FsmFloat money, float amount, int frame)
        {
            Drop();
            cash = money;
            extra = amount;
            original = money.Value;
            money.Value = raised = original + amount;
            raisedFrame = frame;
            if (mask != null)
                mask.Begin(money, original, raised);
            OnChanged();
        }

        public static bool Active { get { return cash != null; } }

        /// <summary>どの順番で動く MOD の Update からも、上乗せ後の額が 1 回は見えたか。</summary>
        public static bool Seen(int frame)
        {
            return frame >= raisedFrame + 2;
        }

        public static void Drop()
        {
            if (cash == null)
                return;
            // 間に別の増減があればそれを残す。なければ計算誤差を出さないよう元の値をそのまま入れる
            cash.Value = cash.Value == raised ? original : cash.Value - extra;
            cash = null;
            OnChanged();
        }

        private static void OnChanged()
        {
            if (Changed != null)
                Changed();
        }

        public static void Tick(int frame, float now)
        {
            if (cash == null)
                return;
            // 支払いを始める前に画面が固まっても、期限切れにはしない
            if (frame <= raisedFrame + 2)
                expires = now + MaxSeconds;
            else if (now > expires)
                Drop();
        }

        private void LateUpdate()
        {
            Tick(Time.frameCount, Time.realtimeSinceStartup);
            mask.Apply(cash != null); // 表示の FSM は Update で書き換えるので、描画前のここで戻す
        }

        private void OnDisable()
        {
            Drop();
        }
    }
}
