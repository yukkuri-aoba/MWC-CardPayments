using HutongGames.PlayMaker;
using MSCLoader;
using UnityEngine;

namespace CardPayments
{
    /// <summary>カード端末 1 台。カード挿入 → 暗証番号 → 照会 → 支払い → カード返却を進める。</summary>
    internal sealed class CardTerminal : MonoBehaviour
    {
        private enum Phase { Idle, Inserting, Pin, Verifying, Preparing, Paying, WaitingOrder, Ejected }

        private const int PinLength = 4;
        private const float ActiveRange = 3.5f;
        private const string TakeReceiptPrompt = "TAKE RECEIPT"; // タクシーのレシートと同じ文言
        private const float CardOutside = -0.215f, CardInside = -0.140f, CardReturned = -0.180f;

        /// <summary>液晶の案内文。すべてゲーム内の ATM・給油機の画面にある文なので、翻訳 MOD の辞書がそのまま使える。</summary>
        private static class Messages
        {
            public const string Welcome = "TERVETULOA!\nSYÖTÄ KORTTI, OLE HYVÄ";
            public const string Wait = "ODOTA, OLE HYVÄ";
            public const string EnterPin = "NÄPPÄILE TUNNUSLUKU\nLOPUKSI PAINA OK";
            public const string Verifying = "KORTTIA VARMENNETAAN";
            public const string PlaceOrder = "VALITSE";
            public const string TakeCard = "OTA KORTTI";
            public const string WrongPin = "VÄÄRÄ TUNNUSLUKU\nOTA KORTTI";
            public const string NoFunds = "TILILLÄ EI KATETTA\nOTA KORTTI, OLE HYVÄ";
            public const string Cancelled = "VIRHE\nTAPAHTUMA KESKEYTETTY";
        }


        private PaymentSite site;
        private Transform handheld, card;
        private Renderer cardRenderer;
        private Collider keypadCollider, cardCollider;
        private ReceiptPrinter receipt;
        private LcdScreen lcd;

        private Phase phase;
        private float phaseTime, duration, amount;
        private string pin = "";
        private bool promptShown;

        private static FsmString guiInteraction;
        private static FsmBool guiUse;
        private static FsmGameObject playerCamera;
        private static string insertPrompt, takePrompt;
        /// <summary>最後にカードを入れた端末。</summary>
        private static CardTerminal cardHolder;

        /// <summary>ゲームの読み込みごとに 1 回、端末を作る前に呼ぶ。</summary>
        public static void Init()
        {
            cardHolder = null;
            guiInteraction = FsmVariables.GlobalVariables.FindFsmString("GUIinteraction");
            guiUse = FsmVariables.GlobalVariables.FindFsmBool("GUIuse");
            playerCamera = FsmVariables.GlobalVariables.FindFsmGameObject("POV");
            insertPrompt = GameTranslation.Choose("INSERT BANK CARD", "INSERT CREDIT CARD");
            takePrompt = GameTranslation.Choose("PICK BANK CARD", "TAKE BANK CARD", "PICK CREDIT CARD", "TAKE CREDIT CARD");
        }

        public static CardTerminal Create(PaymentSite site, TerminalAssets assets)
        {
            Transform register = SceneLookup.Find(site.Config.Register);
            GameObject root = new GameObject("CardTerminal");
            root.SetActive(false); // 組み立て終わるまで Update を走らせない
            root.transform.position = register.position + site.Config.Offset;
            root.transform.rotation = Quaternion.Euler(0f, site.Config.Yaw, 0f);
            root.transform.SetParent(register.parent, true); // レジと一緒に LOD で消える

            CardTerminal terminal = root.AddComponent<CardTerminal>();
            terminal.site = site;
            terminal.Build(assets);
            terminal.SetPhase(Phase.Idle);
            root.SetActive(true);
            return terminal;
        }

        // ---------------------------------------------------------------- 組み立て

        private void Build(TerminalAssets a)
        {
            AddPart("Stand", transform, a.StandMesh, a.StandMaterial);
            if (site.Config.Pole > 0f)
                AddPart("Pole", transform, a.PoleMesh, a.StandMaterial).localScale = new Vector3(1f, site.Config.Pole, 1f);

            // 本体メッシュは +X が表、+Z が上端、+Y が客から見て左
            float tilt = a.HandheldTilt * Mathf.Deg2Rad;
            handheld = AddPart("Handheld", transform, a.HandheldMesh, a.HandheldMaterial);
            handheld.localPosition = a.HandheldPosition;
            handheld.localRotation = Quaternion.LookRotation(new Vector3(0f, Mathf.Sin(tilt), Mathf.Cos(tilt)), Vector3.left);
            handheld.localScale = Vector3.one * a.HandheldScale;

            BoxCollider keys = handheld.gameObject.AddComponent<BoxCollider>();
            keys.center = Vector3.zero;
            keys.size = new Vector3(0.036f, 0.062f, 0.156f);
            keypadCollider = keys;

            BoxCollider reader = gameObject.AddComponent<BoxCollider>();
            reader.center = new Vector3(0f, 0.017f, -0.122f);
            reader.size = new Vector3(0.104f, 0.036f, 0.068f);

            lcd = new LcdScreen(handheld, a);

            // カードは +X 側から差し込む
            card = AddPart("Card", transform, a.CardMesh, a.CardMaterial);
            card.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.right);
            cardRenderer = card.GetComponent<Renderer>();

            // カードは薄くて狙いにくいので判定は厚めにする。動くので、物に当たらないようトリガーにする (視線の判定には影響しない)
            BoxCollider cardBox = card.gameObject.AddComponent<BoxCollider>();
            cardBox.center = Vector3.zero;
            cardBox.size = new Vector3(0.092f, 0.060f, 0.016f);
            cardBox.isTrigger = true;
            cardCollider = cardBox;

            // タクシーのレシートプリンターを、本体の奥に台を付けて立てる
            Transform unit = AddPart("PrinterUnit", transform, a.TowerMesh, a.StandMaterial);
            Transform printer = AddPart("Printer", unit, a.PrinterMesh, a.HandheldMaterial);
            printer.localPosition = a.PrinterPosition;
            printer.localRotation = Quaternion.LookRotation(Vector3.up, Vector3.left);
            printer.gameObject.AddComponent<BoxCollider>().size = new Vector3(0.043f, 0.102f, 0.068f);
            receipt = new ReceiptPrinter(transform, unit.gameObject, printer, a.HandheldMaterial);
        }

        private static Transform AddPart(string name, Transform parent, Mesh mesh, Material material)
        {
            GameObject part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            part.AddComponent<MeshRenderer>().sharedMaterial = material;
            return part.transform;
        }

        // ---------------------------------------------------------------- 進行

        private void Update()
        {
            try
            {
                Step();
            }
            catch (System.Exception e)
            {
                // この端末だけを止める。続けると毎フレーム失敗してログが膨らみ、レジもカード払いのまま戻らないおそれがある
                site.EndCard();
                enabled = false;
                Debug.LogException(e);
                ModConsole.Warning("[Card Payments] The card terminal at " + site.Config.Name + " stopped because of an error. You can still pay with cash.");
                lcd.Show(null, Messages.Cancelled, false);
            }
        }

        private void Step()
        {
            site.Tick();
            receipt.SetInstalled(Options.PrintReceipts); // 離れていても見えるので、距離に関係なく反映する

            GameObject view = playerCamera.Value;
            bool near = view != null && (view.transform.position - transform.position).sqrMagnitude < ActiveRange * ActiveRange;
            if (!near)
            {
                Abandon(); // カードを置いて立ち去った場合は回収したことにする
                return;
            }

            phaseTime += Time.deltaTime;
            receipt.Tick(Time.deltaTime);
            RaycastHit hit = UnifiedRaycast.GetRaycastHit();
            bool onKeypad = hit.collider == keypadCollider;
            bool onReceipt = hit.collider == receipt.PaperCollider;
            // レシート以外は、端末・カード・プリンターのどこを狙っても同じ扱い
            bool aimed = !onReceipt && hit.collider != null && hit.collider.transform.IsChildOf(transform);
            bool clicked = aimed && Input.GetMouseButtonDown(0);
            string prompt = null;

            switch (phase)
            {
                case Phase.Idle:
                    bool accepts = site.AcceptsCard;
                    ShowIdleText(accepts);
                    if (accepts && aimed)
                        prompt = insertPrompt;
                    if (accepts && clicked)
                    {
                        // カードは 1 枚なので、ほかの端末に入れたままなら抜いてくる。
                        // PSK の売店と郵便のように近いと、打った番号が両方に届いて二重に支払ってしまう
                        if (cardHolder != null && cardHolder != this)
                            cardHolder.TakeCardBack();
                        cardHolder = this;
                        SetPhase(Phase.Inserting);
                    }
                    break;

                case Phase.Inserting:
                    MoveCard(CardOutside, CardInside, phaseTime / 0.6f);
                    if (phaseTime > 1f)
                        SetPhase(Phase.Pin);
                    break;

                case Phase.Pin:
                    if (!site.AcceptsCard) // 入力中に現金で払った、商品を戻した など
                    {
                        Eject(null, Messages.Cancelled);
                        break;
                    }
                    char key = onKeypad ? Keypad.KeyAt(handheld.InverseTransformPoint(hit.point)) : Keypad.None;
                    if (key != Keypad.None)
                        prompt = Keypad.Label(key);
                    else if (aimed && !onKeypad)
                        prompt = takePrompt;
                    if (clicked && key != Keypad.None)
                        PressKey(key);
                    else if (clicked && !onKeypad)
                        Eject(null, Messages.Cancelled);
                    else
                        ReadKeyboard();
                    if (phase == Phase.Pin)
                        ShowPinText();
                    break;

                case Phase.Verifying:
                    if (phaseTime > duration)
                        FinishVerification();
                    break;

                case Phase.Preparing:
                    if (!CashEcho.Active) // 支払う前にセーブと重なって外れた
                        CashEcho.Raise(Bank.Cash, amount, Time.frameCount);
                    if (!CashEcho.Seen(Time.frameCount))
                        break;
                    if (site.AmountDue != amount) // この数フレームの間に合計が変わった
                    {
                        site.EndCard();
                        Eject(null, Messages.Cancelled);
                        break;
                    }
                    if (site.BeginCard())
                        SetPhase(Phase.Paying);
                    else
                        Eject(null, Messages.Cancelled);
                    break;

                case Phase.Paying:
                    if (site.PaymentAccepted)
                        Approve(amount);
                    else if (site.Refused) // 確認したあとに残高が減った。悪態はレジ側が言う
                    {
                        site.EndCard();
                        Sounds.Failure(transform);
                        Eject(null, Messages.NoFunds);
                    }
                    else if (phaseTime > 1f)
                    {
                        site.EndCard();
                        Sounds.Failure(transform);
                        Eject(null, Messages.Cancelled);
                    }
                    break;

                case Phase.WaitingOrder:
                    if (aimed)
                        prompt = takePrompt;
                    if (site.Charged.HasValue)
                        Approve(site.Charged.Value);
                    else if (clicked)
                    {
                        site.EndCard();
                        Eject(null, Messages.Cancelled);
                    }
                    break;

                case Phase.Ejected:
                    MoveCard(CardInside, CardReturned, phaseTime / 0.3f);
                    if (aimed)
                        prompt = takePrompt;
                    if (clicked && phaseTime > 0.3f)
                        SetPhase(Phase.Idle);
                    break;
            }
            if (onReceipt)
            {
                prompt = TakeReceiptPrompt;
                if (Input.GetMouseButtonDown(0))
                    receipt.Take();
            }
            ShowPrompt(prompt);
        }

        private void SetPhase(Phase next)
        {
            phase = next;
            phaseTime = 0f;
            // OnDisable からも呼ばれるので SetActive は使わない (親の無効化処理中は切り替えられない)
            cardRenderer.enabled = cardCollider.enabled = next != Phase.Idle;
            switch (next)
            {
                case Phase.Idle:
                    pin = "";
                    break;
                case Phase.Inserting:
                    receipt.Take(); // 前回のレシートが残っていれば片付ける
                    MoveCard(CardOutside, CardInside, 0f);
                    Sounds.Card(transform);
                    lcd.Show(null, Messages.Wait, false);
                    break;
                case Phase.Pin:
                    pin = "";
                    break;
                case Phase.Verifying:
                    duration = Random.Range(1.5f, 4f);
                    lcd.Show(null, Messages.Verifying, false);
                    break;
            }
        }

        private void FinishVerification()
        {
            bool correct;
            try
            {
                correct = Bank.VerifyPin(pin);
            }
            catch (System.Exception e) // セーブファイルを読めない。ここで終えないと、毎フレーム失敗してログが膨らむ
            {
                Debug.LogException(e);
                Sounds.Failure(transform);
                Eject(null, Messages.Cancelled);
                return;
            }
            if (!correct)
            {
                Sounds.Failure(transform);
                Eject(null, Messages.WrongPin);
                return;
            }
            if (!site.AcceptsCard)
            {
                Eject(null, Messages.Cancelled);
                return;
            }
            if (!site.Config.HasTotal)
            {
                if (!site.BeginCard())
                {
                    Eject(null, Messages.Cancelled);
                    return;
                }
                SetPhase(Phase.WaitingOrder);
                lcd.Show("OK", Messages.PlaceOrder, false);
                Sounds.Success(transform);
                return;
            }
            if (site.AmountDue > Bank.Account.Value)
            {
                Sounds.Failure(transform);
                Sounds.Swear(transform);
                Eject(null, Messages.NoFunds);
                return;
            }
            amount = site.AmountDue;
            CashEcho.Raise(Bank.Cash, amount, Time.frameCount);
            SetPhase(Phase.Preparing);
        }

        private void Approve(float charged)
        {
            Eject(Bank.FormatAmount(charged) + " MK  OK", Messages.TakeCard);
            receipt.Start();
        }

        private void Eject(string value, string message)
        {
            SetPhase(Phase.Ejected);
            lcd.Show(value, message, false);
            Sounds.Card(transform);
        }

        private void Abandon()
        {
            ShowPrompt(null);
            receipt.Clear();
            TakeCardBack();
        }

        /// <summary>どの段階でも、カードを回収して待機に戻す。</summary>
        private void TakeCardBack()
        {
            if (phase == Phase.Idle)
                return;
            // 会計がレジに受け付けられた後なら、引き落としは最後まで進める
            if (phase == Phase.WaitingOrder || phase == Phase.Preparing || (phase == Phase.Paying && !site.PaymentAccepted))
                site.EndCard();
            SetPhase(Phase.Idle);
        }

        private void OnDisable()
        {
            if (site == null)
                return;
            site.EndCard(); // LOD で店ごと消えるときはレジの処理も最初からになる
            Abandon();
        }

        // ---------------------------------------------------------------- 入力

        private void ReadKeyboard()
        {
            foreach (char c in Input.inputString)
            {
                if (c >= '0' && c <= '9')
                    PressKey(c);
                else if (c == '\b')
                    PressKey(Keypad.Delete);
                else if (c == '\r' || c == '\n')
                    PressKey(Keypad.Ok);
                if (phase != Phase.Pin)
                    return;
            }
        }

        private void PressKey(char key)
        {
            Sounds.Key(transform);
            if (key >= '0' && key <= '9')
            {
                if (pin.Length < PinLength)
                    pin += key;
            }
            else if (key == Keypad.Delete)
            {
                if (pin.Length > 0)
                    pin = pin.Substring(0, pin.Length - 1);
            }
            else if (key == Keypad.Clear)
            {
                if (pin.Length == 0)
                    Eject(null, Messages.Cancelled);
                pin = "";
            }
            else if (key == Keypad.Ok && pin.Length == PinLength)
                SetPhase(Phase.Verifying);
        }

        // ---------------------------------------------------------------- 表示

        private void ShowIdleText(bool accepts)
        {
            string amount = site.AmountDue > 0f ? Bank.FormatAmount(site.AmountDue) + " MK" : null;
            lcd.Show(amount, Messages.Welcome, !accepts); // 受け付けられないときは「いらっしゃいませ」だけ
        }

        private void ShowPinText()
        {
            string entry = new string('*', pin.Length).PadRight(PinLength, '_');
            if (site.Config.HasTotal)
                entry = Bank.FormatAmount(site.AmountDue) + " MK  " + entry;
            lcd.Show(entry, Messages.EnterPin, false);
        }

        private void ShowPrompt(string text)
        {
            if (text != null)
            {
                guiInteraction.Value = text;
                guiUse.Value = true;
                promptShown = true;
            }
            else if (promptShown)
            {
                guiInteraction.Value = "";
                guiUse.Value = false;
                promptShown = false;
            }
        }

        private void MoveCard(float from, float to, float t)
        {
            card.localPosition = new Vector3(0f, 0.014f, Mathf.Lerp(from, to, t));
        }
    }
}
