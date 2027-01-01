using System;
using System.Collections.Generic;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using MSCLoader;
using UnityEngine;

namespace CardPayments
{
    /// <summary>
    /// 1 つの店の支払い処理。ゲーム本体のレジ FSM をカード払いに対応させる。
    /// 所持金を見るアクションを差し替えるのは、カード払いの処理中だけ。ふだんの現金払いはゲーム本来の部品だけで動くので、
    /// この MOD に問題があっても巻き込まない。
    /// </summary>
    internal sealed class PaymentSite
    {
        private const string PayEvent = "MWC_CARDPAYMENT";
        private const string CashVariable = "PlayerMoney";

        /// <summary>差し替え中のアクション 1 つ分。</summary>
        private struct Hook
        {
            public FsmState State;
            public FsmStateAction Original, Card;
        }

        private readonly PlayMakerFSM[] fsms;
        private readonly List<Hook> hooks = new List<Hook>();
        private bool hooked, cardMode;
        /// <summary>所持金の確認をしている (= 客が直接操作する) FSM。</summary>
        private readonly List<PlayMakerFSM> counters = new List<PlayMakerFSM>();
        private readonly FsmFloat due;
        private readonly FsmEvent payEvent;
        private bool leftPayable;
        /// <summary>残高不足でレジに断られたときのステート。</summary>
        private readonly string refusedState;
        private readonly DeliveryLog delivery;
        /// <summary>かごの商品を 1 つずつ取り出すアクション。</summary>
        private readonly List<HashTableGetNext> cartReaders = new List<HashTableGetNext>();

        public SiteConfig Config { get; private set; }

        /// <summary>true の間、この店の支払いは所持金ではなく口座から引かれる。</summary>
        public bool CardMode
        {
            get { return cardMode; }
            private set
            {
                cardMode = value;
                UpdateHooks();
            }
        }

        /// <summary>直近の BeginCard 以降に引き落とされた金額 (未払いなら null)。</summary>
        public float? Charged { get; private set; }

        public PaymentSite(SiteConfig config) : this(config, LocateFsms(config)) { }

        internal PaymentSite(SiteConfig config, PlayMakerFSM[] fsms)
        {
            Config = config;
            this.fsms = fsms;

            int charges = 0;
            foreach (PlayMakerFSM fsm in fsms)
            {
                fsm.Fsm.InitData(); // 非アクティブな FSM もここでアクションを読み込ませる (2 回目以降は何もしない)
                charges += FindCashActions(fsm);
            }
            if (counters.Count == 0 || charges == 0)
                throw new Exception("payment actions not found");

            if (config.HasTotal)
            {
                due = fsms[0].FsmVariables.GetFsmFloat(config.Due);
                payEvent = AddPayTransition(fsms[0]);
                refusedState = FindRefusedState(fsms[0]);
                FindCartReaders(fsms[0]);
                if (config.LogDelivery)
                    delivery = new DeliveryLog(config.Name, fsms[0]);
            }
            CashEcho.Changed += UpdateHooks;
        }

        private static PlayMakerFSM[] LocateFsms(SiteConfig config)
        {
            PlayMakerFSM[] result = new PlayMakerFSM[config.Fsms.Length];
            for (int i = 0; i < result.Length; i++)
                result[i] = SceneLookup.FindFsm(SceneLookup.Find(config.Fsms[i].Path), config.Fsms[i].FsmName);
            return result;
        }

        /// <returns>所持金からの「引き落とし」アクションの数。</returns>
        private int FindCashActions(PlayMakerFSM fsm)
        {
            int charges = 0;
            foreach (FsmState state in fsm.FsmStates)
            {
                foreach (FsmStateAction action in state.Actions)
                {
                    FsmStateAction card = ForCard(action);
                    if (card is CardFloatCompare)
                    {
                        if (!counters.Contains(fsm))
                            counters.Add(fsm);
                    }
                    else if (card != null)
                        charges++;
                }
            }
            return charges;
        }

        /// <summary>所持金を見る・減らすアクションなら、そのカード払い版を返す。ほかは null。</summary>
        private FsmStateAction ForCard(FsmStateAction action)
        {
            FloatCompare compare = action as FloatCompare;
            if (compare != null)
                return IsCash(compare.float2) ? new CardFloatCompare(compare, this) : null;
            FloatSubtract subtract = action as FloatSubtract;
            if (subtract != null)
                return IsCash(subtract.floatVariable) ? new CardFloatSubtract(subtract, this) : null;
            FloatOperator op = action as FloatOperator;
            if (op != null && op.operation == FloatOperator.Operation.Subtract && IsCash(op.float1) && IsCash(op.storeResult))
                return new CardFloatOperator(op, this);
            return null;
        }

        /// <summary>
        /// カード払いの間と、所持金を上乗せしている間 (どの店のレジも、上乗せ分を手持ちに数えてはいけない) だけ差し替える。
        /// ほかの MOD があとからアクションを足したり入れ替えたりしても合うように、毎回いまの並びから探す。
        /// </summary>
        private void UpdateHooks()
        {
            bool wanted = cardMode || CashEcho.Active;
            if (hooked == wanted)
                return;
            hooked = wanted;
            if (!wanted)
            {
                foreach (Hook hook in hooks)
                    Replace(hook.State, hook.Card, hook.Original);
                hooks.Clear();
                return;
            }
            foreach (PlayMakerFSM fsm in fsms)
            {
                if (fsm == null)
                    continue;
                foreach (FsmState state in fsm.FsmStates)
                {
                    foreach (FsmStateAction action in state.Actions)
                    {
                        FsmStateAction card = ForCard(action);
                        if (card != null)
                            hooks.Add(new Hook { State = state, Original = action, Card = card });
                    }
                }
            }
            foreach (Hook hook in hooks)
                Replace(hook.State, hook.Original, hook.Card);
        }

        private static void Replace(FsmState state, FsmStateAction from, FsmStateAction to)
        {
            int index = Array.IndexOf(state.Actions, from);
            if (index >= 0)
                state.Actions[index] = to;
        }

        private static bool IsCash(FsmFloat variable)
        {
            return variable != null && variable.Name == CashVariable;
        }

        /// <summary>レジ本体にカーソルを合わせていなくても支払いを始められるよう、専用イベントを足す。</summary>
        private static FsmEvent AddPayTransition(PlayMakerFSM fsm)
        {
            bool found = false;
            foreach (FsmState state in fsm.FsmStates)
                found |= state.Name == Sites.CheckMoneyState;
            if (!found)
                throw new Exception("state not found: " + Sites.CheckMoneyState);

            FsmEvent ev = FsmEvent.GetFsmEvent(PayEvent);
            List<FsmTransition> transitions = new List<FsmTransition>(fsm.FsmGlobalTransitions);
            transitions.Add(new FsmTransition { FsmEvent = ev, ToState = Sites.CheckMoneyState });
            fsm.Fsm.GlobalTransitions = transitions.ToArray();
            return ev;
        }

        /// <summary>所持金の確認で「足りない」と判定されたときの行き先。見つからなければ null。</summary>
        private static string FindRefusedState(PlayMakerFSM fsm)
        {
            foreach (FsmState state in fsm.FsmStates)
            {
                if (state.Name != Sites.CheckMoneyState)
                    continue;
                foreach (FsmStateAction action in state.Actions)
                {
                    FloatCompare compare = action as FloatCompare;
                    if (compare == null || !IsCash(compare.float2) || compare.greaterThan == null)
                        continue;
                    foreach (FsmTransition transition in state.Transitions)
                    {
                        if (transition.EventName == compare.greaterThan.Name)
                            return transition.ToState;
                    }
                }
            }
            return null;
        }

        private void FindCartReaders(PlayMakerFSM fsm)
        {
            foreach (FsmState state in fsm.FsmStates)
            {
                foreach (FsmStateAction action in state.Actions)
                {
                    HashTableGetNext reader = action as HashTableGetNext;
                    if (reader != null && reader.reset != null)
                        cartReaders.Add(reader);
                }
            }
        }

        private static bool IsRunning(PlayMakerFSM fsm)
        {
            return fsm != null && fsm.enabled && fsm.gameObject.activeInHierarchy;
        }

        private bool InPayableState
        {
            get { return IsRunning(fsms[0]) && Array.IndexOf(Config.Payable, fsms[0].ActiveStateName) >= 0; }
        }

        /// <summary>いま請求されている金額。注文時払いの店や、支払うものがないときは 0。</summary>
        public float AmountDue
        {
            get { return Config.HasTotal && !CardMode && InPayableState && due.Value > 0.004f ? due.Value : 0f; }
        }

        /// <summary>カードを受け付けられる状態か。</summary>
        public bool AcceptsCard
        {
            get
            {
                if (CardMode)
                    return false;
                if (Config.HasTotal)
                    return AmountDue > 0f;
                // 閉店中や、検査を注文済みのときは注文用オブジェクトごと消えている
                return counters.Exists(IsRunning);
            }
        }

        /// <summary>以後の支払いを口座払いにする。合計が出ているレジならそのまま会計を始める。</summary>
        /// <returns>引き落とし処理が見つからず、カードでは払えないときは false。</returns>
        public bool BeginCard()
        {
            Charged = null;
            leftPayable = false;
            CardMode = true;
            if (!hooks.Exists(h => !(h.Card is CardFloatCompare)))
            {
                EndCard();
                return false;
            }
            if (Config.HasTotal)
            {
                // ゲームのレジは「かごの何番目まで出したか」を次の会計まで覚えている。前の会計が途中で止められていると
                // 続きから始まり、手前の商品が出てこないので、必ず最初から出させる
                foreach (HashTableGetNext reader in cartReaders)
                    reader.reset.Value = true;
                Exception error = Try(delegate { fsms[0].Fsm.Event(payEvent); });
                if (error != null)
                    Debug.LogException(error);
                Tick();
            }
            return true;
        }

        /// <summary>会計処理がレジ側に受け付けられたか。</summary>
        public bool PaymentAccepted { get { return Charged.HasValue || (leftPayable && !Refused); } }

        /// <summary>レジに「お金が足りない」と断られたか。</summary>
        public bool Refused
        {
            get { return CardMode && refusedState != null && fsms[0].ActiveStateName == refusedState; }
        }

        public void EndCard()
        {
            CardMode = false;
            CashEcho.Drop();
        }

        /// <summary>Fleetari のように会計開始から引き落としまで間がある店があるため、レジの状態を見て後始末する。</summary>
        public void Tick()
        {
            if (delivery != null)
                delivery.Tick();
            if (!CardMode || !Config.HasTotal)
                return;
            if (!InPayableState)
                leftPayable = true;
            else if (leftPayable)
                EndCard(); // 引き落とされないまま会計待ちに戻った
        }

        internal void OnCharged(float amount)
        {
            Charged = amount;
            CardMode = false;
            CashEcho.Drop();
            if (delivery != null)
                delivery.Begin(amount);
            RecordStatement(amount);
        }

        /// <summary>
        /// 取引明細に載せる。ここはレジの引き落とし処理の途中なので、失敗してもレジを止めない。
        /// 止めると、同じステートの末尾に処理を足している MOD の商品が渡されなくなる。
        /// </summary>
        private void RecordStatement(float amount)
        {
            Exception error = Try(delegate { Bank.AddStatement(Config.Statement, amount); });
            if (error != null)
                ModConsole.Warning("[Card Payments] Could not add to the transaction list: " + error.Message);
        }

        /// <summary>
        /// ゲームの FSM を動かす。途中で例外が出ても (ほかの MOD が処理を足していることがある) 端末は止めず、
        /// PlayMaker の実行スタックも元に戻す。
        /// </summary>
        /// <returns>出た例外。なければ null。</returns>
        private static Exception Try(Action action)
        {
            int depth = FsmExecutionStack.StackCount;
            try
            {
                action();
                return null;
            }
            catch (Exception e)
            {
                while (FsmExecutionStack.StackCount > depth)
                    FsmExecutionStack.PopFsm();
                return e;
            }
        }
    }
}
