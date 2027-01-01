using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;

namespace CardPayments
{
    // 元のアクションを「同じ位置で」置き換える派生クラス。
    // カード払いの処理中だけ PaymentSite がレジに入れ、終わったら元のアクションを戻す。
    // CardMode の間は参照先を所持金 (PlayerMoney) から口座残高に替え、そうでなければ元の動作のまま。
    // アクションの追加や削除をしないので、インデックスで FSM をいじる他の MOD と衝突しにくい。

    internal interface ICardHook
    {
        PaymentSite Site { get; }
    }

    internal sealed class CardFloatCompare : FloatCompare, ICardHook
    {
        public PaymentSite Site { get; private set; }

        public CardFloatCompare(FloatCompare source, PaymentSite site)
        {
            Site = site;
            Name = source.Name;
            Enabled = source.Enabled;
            float1 = source.float1;
            float2 = source.float2;
            tolerance = source.tolerance;
            equal = source.equal;
            lessThan = source.lessThan;
            greaterThan = source.greaterThan;
            everyFrame = source.everyFrame;
        }

        public override void OnEnter()
        {
            if (!Site.CardMode)
            {
                // カードの支払い直前に現金でも払おうとしたとき、上乗せ分まで手持ちに数えると、足りなくても買えてしまう
                CashEcho.Drop();
                base.OnEnter();
                return;
            }
            FsmFloat cash = float2;
            float2 = Bank.Account;
            try { base.OnEnter(); }
            finally { float2 = cash; }
        }
    }

    internal sealed class CardFloatSubtract : FloatSubtract, ICardHook
    {
        public PaymentSite Site { get; private set; }

        public CardFloatSubtract(FloatSubtract source, PaymentSite site)
        {
            Site = site;
            Name = source.Name;
            Enabled = source.Enabled;
            floatVariable = source.floatVariable;
            subtract = source.subtract;
            everyFrame = source.everyFrame;
            perSecond = source.perSecond;
        }

        public override void OnEnter()
        {
            if (!Site.CardMode)
            {
                base.OnEnter();
                return;
            }
            FsmFloat cash = floatVariable;
            float amount = subtract.Value;
            floatVariable = Bank.Account;
            try { base.OnEnter(); }
            finally { floatVariable = cash; }
            Site.OnCharged(amount);
        }
    }

    /// <summary>郵便の支払いだけは PlayerMoney = PlayerMoney - Price という形で書かれている。</summary>
    internal sealed class CardFloatOperator : FloatOperator, ICardHook
    {
        public PaymentSite Site { get; private set; }

        public CardFloatOperator(FloatOperator source, PaymentSite site)
        {
            Site = site;
            Name = source.Name;
            Enabled = source.Enabled;
            float1 = source.float1;
            float2 = source.float2;
            operation = source.operation;
            storeResult = source.storeResult;
            everyFrame = source.everyFrame;
        }

        public override void OnEnter()
        {
            if (!Site.CardMode)
            {
                base.OnEnter();
                return;
            }
            FsmFloat cash = float1;
            float amount = float2.Value;
            float1 = storeResult = Bank.Account;
            try { base.OnEnter(); }
            finally { float1 = storeResult = cash; }
            Site.OnCharged(amount);
        }
    }
}
