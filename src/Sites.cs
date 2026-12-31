using System;
using UnityEngine;

namespace CardPayments
{
    /// <summary>支払い処理を持つ PlayMaker FSM の場所。</summary>
    internal struct FsmPath
    {
        public readonly string Path;
        public readonly string FsmName;

        public FsmPath(string path, string fsmName)
        {
            Path = path;
            FsmName = fsmName;
        }
    }

    /// <summary>端末 1 台分の設定。</summary>
    internal sealed class SiteConfig
    {
        public string Name;
        /// <summary>銀行の取引明細に載る店名。</summary>
        public string Statement;
        /// <summary>隣に端末を置くレジ (cash_register) のパス。</summary>
        public string Register;
        /// <summary>レジからのワールド座標オフセット。</summary>
        public Vector3 Offset;
        /// <summary>端末の向き。forward が客と反対側を向く。</summary>
        public float Yaw;
        /// <summary>支柱の高さ (0 なら直置き)。</summary>
        public float Pole;
        /// <summary>所持金の確認・引き落としをしている FSM。</summary>
        public FsmPath[] Fsms;

        // --- 合計金額が先に決まるレジのみ (null なら「先にカード、次に注文」方式) ---
        /// <summary>請求額の変数名。</summary>
        public string Due;
        /// <summary>支払い待ちとみなすステート。</summary>
        public string[] Payable;

        public bool HasTotal { get { return Due != null; } }

        /// <summary>支払い後に商品が出たかをログに残すか。</summary>
        public bool LogDelivery;

        /// <summary>設定でオンにしたときだけ置く場所の条件 (null なら常に置く)。</summary>
        public Func<bool> Option;

        public bool Enabled { get { return Option == null || Option(); } }
    }

    internal static class Sites
    {
        /// <summary>全レジ共通: ここへ遷移させると支払い処理が始まる。</summary>
        public const string CheckMoneyState = "Check money";

        private static readonly string[] WaitStates = { "Wait player", "Wait button" };
        private static readonly string[] WaitCheckStates = { "Wait player", "Wait button", "Check purchase" };

        /// <summary>
        /// PSK の給油機をカードで使ったときに、ゲームが取引明細へ書く名前。PSK 内の店はすべてこれに揃える。
        /// 明細に出てくる店名はゲーム内でこれだけなので、ほかの店の名前はこの MOD で付けている。
        /// </summary>
        private const string PskStatement = "PSKPerajarviAutom";

        private const string Store = "PERAPORTTI/ActiveFunctions/Store/";
        private const string Restaurant = "PERAPORTTI/Building/LOD100/Restaurant/";
        private const string Pub = "STORE_AREA/Stuff/LOD/";
        private const string FoodTent = "RACES/SausageHutFunctions/LOD/Open/";

        public static readonly SiteConfig[] All =
        {
            new SiteConfig
            {
                Name = "PSK Store", Statement = PskStatement,
                Register = Store + "Cashier/StoreCashRegister/cash_register",
                Offset = new Vector3(-0.062f, 0.054f, -0.297f), Yaw = 90f, Pole = 0.242f,
                Fsms = new[] { new FsmPath(Store + "Cashier/StoreCashRegister/CashRegisterLogic", "Data") },
                Due = "PriceTotal", Payable = WaitStates, LogDelivery = true,
            },
            new SiteConfig
            {
                Name = "PSK Post", Statement = PskStatement,
                Register = Store + "PostOffice/PostCashRegister/cash_register",
                Offset = new Vector3(-0.621f, -0.063f, 0.231f), Yaw = 180f,
                Fsms = new[] { new FsmPath(Store + "PostOffice/NotificationsPile", "Use") },
                Due = "Price", Payable = WaitStates,
            },
            new SiteConfig
            {
                Name = "PSK Grill", Statement = PskStatement,
                Register = Restaurant + "BurgerCashRegister/cash_register",
                Offset = new Vector3(0.349f, -0.060f, 0.239f), Yaw = 180f,
                Fsms = new[] { new FsmPath(Restaurant + "BurgerCashRegister/CashRegisterLogic", "Data") },
                Due = "PriceTotal", Payable = WaitStates,
            },
            new SiteConfig
            {
                Name = "PSK A la Carte", Statement = PskStatement,
                Register = Restaurant + "AlaCarteRegister/cash_register",
                // 手前におぼんのレールがあるので、カードを出しても縁を越えない奥行きにする
                Offset = new Vector3(-0.300f, -0.050f, 0.050f), Yaw = 180f,
                Fsms = new[] { new FsmPath(Restaurant + "AlaCarteRegister/CashRegisterLogic", "Data") },
                Due = "PriceTotal", Payable = WaitStates,
            },
            new SiteConfig
            {
                Name = "Fleetari", Statement = "FleetariKorjaamo",
                Register = "REPAIRSHOP/LOD/Store/CashRegister/FleetariCashRegister/cash_register",
                Offset = new Vector3(-0.448f, -0.188f, 0.739f), Yaw = 65.7f,
                Fsms = new[] { new FsmPath("REPAIRSHOP/LOD/Store/CashRegister/FleetariCashRegister/cash_register/cash_register_screen/CashRegisterLogic", "Data") },
                Due = "PriceTotal", Payable = WaitCheckStates,
            },
            new SiteConfig
            {
                Name = "Wastewater Plant", Statement = "Jatevedenpuhdist",
                Register = "WATERFACILITY/LOD/Desk/cash_register 1",
                Offset = new Vector3(0.107f, -0.188f, -0.362f), Yaw = -90f,
                Fsms = new[] { new FsmPath("WATERFACILITY/LOD/Desk/cash_register 1/cash_register_screen/CashRegisterLogic", "Data") },
                // 料金の提示後、係員がぶつぶつ言いながら待っている間のステート
                Due = "HandlingCost", Payable = new[]
                {
                    "Check purchase", "Delay", "No delay", "State 4",
                    "Line 1", "Line 2", "Line 3", "Line 4", "Line 5", "Line 6", "Line 7", "Line 8", "Line 9", "Line 10",
                },
            },
            new SiteConfig
            {
                Name = "Pub Nappo", Statement = "PubNappo",
                Register = Pub + "GFX_Pub/PubCashRegister/cash_register",
                Offset = new Vector3(0.987f, -0.187f, 0.517f), Yaw = -28.6f,
                Fsms = new[]
                {
                    new FsmPath(Pub + "ActivateBar/OrderList/1", "Buy"),
                    new FsmPath(Pub + "ActivateBar/OrderList/2", "Buy"),
                    new FsmPath(Pub + "ActivateBar/OrderList/3", "Buy"),
                    new FsmPath(Pub + "ActivateBar/OrderList/4", "Buy"),
                    new FsmPath(Pub + "ActivateBar/OrderList/5", "Buy"),
                    new FsmPath(Pub + "GFX_Pub/PubCashRegister/CashRegisterLogic", "Data"),
                },
            },
            new SiteConfig
            {
                Name = "Vehicle Inspection", Statement = "Katsastus",
                Register = "INSPECTION/LOD/inspection_desk/CashRegister/InspectionCashRegister/cash_register",
                Offset = new Vector3(0.363f, -0.063f, 0.131f), Yaw = -24.8f,
                Fsms = new[]
                {
                    new FsmPath("INSPECTION/Functions/OrderStandard", "Use"),
                    new FsmPath("INSPECTION/Functions/OrderMuseum", "Use"),
                },
            },

            // --- ここから下は、ゲーム内で現金商売として描かれている場所。設定でオンにしたときだけ置く ---
            new SiteConfig
            {
                Name = "Flea Market", Statement = "Kirpputori",
                Option = () => Options.FleaMarketTerminal,
                Register = "FleaMarket/LOD/FleaCashRegister/cash_register",
                Offset = new Vector3(0.332f, -0.183f, -0.009f), Yaw = -24.8f,
                Fsms = new[] { new FsmPath("FleaMarket/LOD/FleaCashRegister/CashRegisterLogic", "Data") },
                Due = "TotalFinal", Payable = WaitStates,
            },
            new SiteConfig
            {
                // レジがないので手提げ金庫を基準にする。金庫と同じく営業中だけ表示される
                Name = "Food Tent", Statement = "Makkarakoju",
                Option = () => Options.FoodTentTerminal,
                Register = FoodTent + "coinbox",
                Offset = new Vector3(0.137f, -0.043f, 0.422f), Yaw = 237.3f,
                Fsms = new[]
                {
                    new FsmPath(FoodTent + "Functions/Both", "Buy"),
                    new FsmPath(FoodTent + "Functions/Sausage", "Buy"),
                    new FsmPath(FoodTent + "Functions/Coffee", "Buy"),
                },
            },
        };
    }
}
