using HutongGames.PlayMaker;
using UnityEngine;

namespace CardPayments
{
    /// <summary>所持金を一時的に上乗せしている間、画面の所持金表示を元の文字のまま保つ。</summary>
    internal sealed class HudMask
    {
        /// <summary>上乗せを戻したあとも、表示の FSM が追いつくまで見張るフレーム数。</summary>
        private const int TailFrames = 3;

        private readonly TextMesh hud;
        private FsmFloat cash;
        private float original, raised;
        private string text;
        private int tail;

        public HudMask(TextMesh hud)
        {
            this.hud = hud;
        }

        public void Begin(FsmFloat money, float before, float after)
        {
            if (hud == null)
                return;
            if (cash == null) // 見張っている途中なら、最初に控えた文字のほうが正しい
                text = hud.text;
            cash = money;
            original = before;
            raised = after;
            tail = TailFrames;
        }

        public void Apply(bool active)
        {
            if (cash == null || hud == null)
                return;
            // ほかの理由で所持金が変わったら、表示はゲームに任せる
            if (cash.Value != original && cash.Value != raised)
            {
                cash = null;
                return;
            }
            if (hud.text != text)
                hud.text = text;
            if (!active && --tail <= 0)
                cash = null;
        }
    }
}
