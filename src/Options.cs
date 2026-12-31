using System;
using MSCLoader;

namespace CardPayments
{
    /// <summary>MSCLoader の設定画面で変えられる項目。</summary>
    internal static class Options
    {
        private static SettingsCheckBox printReceipts, fleaMarket, foodTent, logPayments;

        /// <summary>カード払いのときにレシートを印字するか。現金払いではレシートが出ないので、標準ではオフ。</summary>
        public static bool PrintReceipts { get { return IsOn(printReceipts); } }

        // ゲーム内で現金商売として描かれている場所なので、標準ではオフ
        public static bool FleaMarketTerminal { get { return IsOn(fleaMarket); } }
        public static bool FoodTentTerminal { get { return IsOn(foodTent); } }

        /// <summary>商品がすべて出たカード払いもログに残すか。足りないときは、この設定に関係なく残す。</summary>
        public static bool LogPayments { get { return IsOn(logPayments); } }

        /// <param name="onSitesChanged">端末を置く場所の設定が変わったときに呼ぶ。</param>
        public static void Create(Action onSitesChanged)
        {
            printReceipts = Settings.AddCheckBox("printReceipts", "Print receipts for card payments", false);
            fleaMarket = Settings.AddCheckBox("fleaMarketTerminal", "Card terminal at the flea market", false, onSitesChanged);
            foodTent = Settings.AddCheckBox("foodTentTerminal", "Card terminal at the race venue food tent", false, onSitesChanged);
            logPayments = Settings.AddCheckBox("logPayments", "Log every card payment at the PSK store (for bug reports)", false);
        }

        private static bool IsOn(SettingsCheckBox box)
        {
            return box != null && box.GetValue();
        }
    }
}
