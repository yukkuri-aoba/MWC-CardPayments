using System;
using HutongGames.PlayMaker;

namespace CardPayments
{
    /// <summary>ゲーム本体の銀行口座・暗証番号・取引明細への窓口。ATM / 給油機と同じデータを使う。</summary>
    internal static class Bank
    {
        private const string PinTag = "CreditCardPIN";

        private static FsmString pinCode;
        private static FsmString saveFile;
        private static PlayMakerFSM statement;

        public static FsmFloat Account { get; private set; }
        public static FsmFloat Cash { get; private set; }

        public static void Init()
        {
            Init(SceneLookup.FindFsm(SceneLookup.Find("Systems/BankAccount"), "Data"));
        }

        internal static void Init(PlayMakerFSM statementFsm)
        {
            FsmVariables globals = FsmVariables.GlobalVariables;
            Account = Require(globals.FindFsmFloat("PlayerBankAccount"), "PlayerBankAccount");
            Cash = Require(globals.FindFsmFloat("PlayerMoney"), "PlayerMoney");
            pinCode = Require(globals.FindFsmString("PlayerPINcode"), "PlayerPINcode");
            saveFile = Require(globals.FindFsmString("SavePlayerData"), "SavePlayerData");

            statement = statementFsm;
        }

        private static string PinPath { get { return saveFile.Value + "?tag=" + PinTag; } }

        /// <summary>暗証番号が登録済みか。未登録なら最初に入力した番号が登録される (ATM と同じ仕様)。</summary>
        public static bool HasPin { get { return ES2.Exists(PinPath); } }

        public static bool VerifyPin(string entered)
        {
            if (!HasPin)
            {
                pinCode.Value = entered;
                ES2.Save(entered, PinPath);
                return true;
            }
            pinCode.Value = ES2.Load<string>(PinPath);
            return pinCode.Value == entered;
        }

        /// <summary>ATM の「Tapahtumat (取引履歴)」に 1 行追加する。書式は給油機のカード払いに合わせる。</summary>
        public static void AddStatement(string description, float amount)
        {
            FsmVariables vars = statement.FsmVariables;
            vars.GetFsmString("DataDescription").Value = description;
            vars.GetFsmString("DataValue").Value = FormatAmount(amount) + "-";
            statement.SendEvent("UPDATE");
        }

        public static string FormatAmount(float amount)
        {
            return amount.ToString("0.00");
        }

        private static T Require<T>(T variable, string name) where T : class
        {
            if (variable == null)
                throw new Exception("global variable " + name);
            return variable;
        }
    }
}
