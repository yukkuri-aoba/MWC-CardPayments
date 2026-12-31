using System;
using System.Collections.Generic;
using MSCLoader;

namespace CardPayments
{
    public class CardPaymentsMod : Mod
    {
        public override string ID => "CardPayments";
        public override string Name => "Card Payments";
        public override string Author => "yukkuri__aoba";
        public override string Version => "1.4.4";
        public override string Description => "Adds bank card terminals next to cash registers. Made with the help of Claude Opus 5.6 (contains AI generated code).";
        public override Game SupportedGames => Game.MyWinterCar;

        private readonly Dictionary<SiteConfig, CardTerminal> terminals = new Dictionary<SiteConfig, CardTerminal>();
        private TerminalAssets assets;

        public override void ModSetup()
        {
            SetupFunction(Setup.ModSettings, ModSettings);
            SetupFunction(Setup.OnLoad, OnLoad);
            SetupFunction(Setup.OnSave, CashEcho.Drop);
        }

        private void ModSettings()
        {
            Options.Create(UpdateSites);
        }

        private void OnLoad()
        {
            terminals.Clear();
            assets = null;
            try
            {
                Bank.Init();
                TerminalAssets loaded = TerminalAssets.Load();
                GameTranslation.Init();
                CardTerminal.Init();
                CashEcho.Init();
                assets = loaded;
            }
            catch (Exception e)
            {
                ModConsole.Error("[Card Payments] Disabled, required game assets were not found: " + e.Message);
                return;
            }
            UpdateSites();
            ModConsole.Print("[Card Payments] Installed " + terminals.Count + " card terminals");
        }

        /// <summary>設定に合わせて端末を置く・片付ける。ゲーム中に設定を変えたときもその場で反映する。</summary>
        private void UpdateSites()
        {
            if (assets == null || ModLoader.CurrentScene != CurrentScene.Game)
                return;
            foreach (SiteConfig config in Sites.All)
            {
                CardTerminal terminal;
                if (terminals.TryGetValue(config, out terminal))
                {
                    terminal.gameObject.SetActive(config.Enabled);
                    continue;
                }
                if (!config.Enabled)
                    continue; // オフのままの場所には、ゲームの処理も含めて一切触れない
                try
                {
                    terminals[config] = CardTerminal.Create(new PaymentSite(config), assets);
                }
                catch (Exception e)
                {
                    // 1 か所の失敗 (ゲーム更新での構成変更など) で他の店まで止めない
                    ModConsole.Warning("[Card Payments] Could not install: " + config.Name + " (" + e.Message + ")");
                }
            }
        }
    }
}
