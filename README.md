# Card Payments (My Winter Car)

[English](#english) | [日本語](#日本語)

## English

A MSCLoader mod for My Winter Car that puts a card terminal next to the cash registers, so you can pay with your bank card.
Author: yukkuri__aoba (made with the help of Claude Opus 5.6)

Source code: https://github.com/yukkuri-aoba/MWC-CardPayments

### Requirements and installation

1. Install [MSCLoader](https://github.com/piotrulos/MSCModLoader) for My Winter Car.
2. Put `CardPayments.dll` in the game's `Mods` folder.

You can add it to an existing save. To uninstall, delete the file.
The only thing the mod itself writes to your save is the game's own PIN entry. The game saves your balance and transaction list as usual.

### How to use

- **Click the cash register** to pay in cash, exactly as before.
- **Click the card terminal** to insert your card, enter your 4-digit PIN, press OK and wait for the check. Then click the card (or the terminal) to take the card back.

Type the PIN with the number keys and Enter, or click the keys on the terminal.
`<` or Backspace deletes one digit and `C` clears all of them. Pressing `C` with nothing entered cancels the payment.
Walking away also cancels it, unless the payment has already gone through.

Two high beeps mean the payment went through. A low buzz means it failed, for example because of a wrong PIN or not enough money in the account.

The PIN and the bank account are the same ones the ATM and the fuel pump use. If you have not set a PIN yet, the first one you enter
becomes your PIN, just like in the base game. Card payments also show up in the ATM's transaction list.

| Place | How it works |
|---|---|
| PSK store, post office, grill, à la carte | Use the terminal once the total is shown |
| Fleetari, wastewater plant | Use the terminal once the total is shown |
| Pub Nappo, vehicle inspection | Use the terminal first, then order when it shows `OK / VALITSE` |

The pub and the inspection office work the other way round because the game charges you the moment you order.

The flea market and the food tent at the race venue have no terminal by default, because the game shows them as cash-only businesses.
You can turn them on in the settings.

### Settings

You can change these in MSCLoader's mod settings. They are all off by default, and changes take effect right away, even during a game.

| Setting | What it does |
|---|---|
| Print receipts for card payments | Adds a small printer to the terminals and prints a receipt after each card payment. Click the receipt to take it, or just leave it |
| Card terminal at the flea market | Puts a terminal in the flea market. Use it once the total is shown |
| Card terminal at the race venue food tent | Puts a terminal in the food tent at the race venue. Use the terminal first, then order |
| Log every card payment at the PSK store | Writes one line to `output_log.txt` for each card payment there. Only useful for bug reports. If items are missing, a line is written even when this is off |

### Display language

All messages on the terminal's display are Finnish texts that already exist on the game's ATM and fuel pump.

| Text | Meaning |
|---|---|
| TERVETULOA! SYÖTÄ KORTTI, OLE HYVÄ | Welcome! Please insert your card |
| NÄPPÄILE TUNNUSLUKU, LOPUKSI PAINA OK | Enter your PIN, then press OK |
| KORTTIA VARMENNETAAN / ODOTA, OLE HYVÄ | Checking the card / Please wait |
| VALITSE | Choose (order now to pay by card) |
| OTA KORTTI | Take your card |
| VÄÄRÄ TUNNUSLUKU / TILILLÄ EI KATETTA | Wrong PIN / Not enough money in the account |
| VIRHE, TAPAHTUMA KESKEYTETTY | Error, transaction cancelled |

### Using it with other mods

Some mods that sell their own goods at the registers check whether your cash went down to tell if you paid.
To make those mods hand over the goods, at places where you pay a shown total, a card payment adds the price to your cash just before paying and removes it again as the payment goes through.
The cash shown on screen stays the same, your cash never goes negative, and the money is only taken from your bank account.

### What comes from the game and what was made for this mod

`CardPayments.dll` does not contain any game assets. The mod borrows them from the running game.

**From the game (borrowed at runtime, not included)**

| Element | Where the game uses it |
|---|---|
| Terminal body with the display and keys | Taxi payment terminal, `taxi_cashmachine` |
| Bank card | ATM and fuel pump card, `credit_card` |
| Receipt printer (only when enabled in the settings) | Taxi printer, `taxi_printer` |
| Print on the receipt | Taxi receipt image |
| Display font | Fuel pump screen font, `VT323-Regular` |
| Sounds | ATM beeps and card sound, taxi printer and paper tear, the player's swearing. The success and failure beeps are ATM beeps played at a different pitch |
| Display messages and on-screen prompts | Texts from the ATM, fuel pump and taxi |
| Checkout, bank account, PIN and transaction list | The game's own logic and data |
| PSK's name in the transaction list | `PSKPerajarviAutom`, the same as paying by card at the PSK fuel pump |

**Made for this mod**

| Element | File |
|---|---|
| Stand with the card slot, pole for the store, base for the printer | `src/Resources/terminal.obj` |
| Stand surface, "PANKKIKORTTI" (bank card) label, digits and colours on the keys | `src/Resources/terminal.png` |
| Shape of the receipt paper and its printing animation | `src/ReceiptPrinter.cs` |
| Terminal behaviour, card payment handling, placement | `src/*.cs` |
| Names in the transaction list for places other than PSK (PubNappo, Katsastus and so on) | `src/Sites.cs` |

`tools/build_model.py` generates `terminal.obj` and `terminal.png` from scratch. No game files were edited to make them.
The stand's size and the key positions were measured to fit the game's terminal. The label and key texts are images drawn with Arial Bold.
The stand's material settings (shader) are copied from the game's terminal at runtime.

### Build

You need the [.NET SDK](https://dotnet.microsoft.com/download) and the game with MSCLoader installed, because the build uses the game's own DLLs. They are not included here.

```
dotnet build src -c Release      # add -p:GameDir="..." if the game is installed somewhere else
python tools/build_model.py      # regenerates the model and texture (needs Pillow)
```

To move a terminal, change its `Offset` (metres from the register) and `Yaw` (rotation) in `src/Sites.cs`.

### Credits and license

- Author: yukkuri__aoba
- Made with the help of Claude Opus 5.6, an AI by Anthropic. Claude generated the code, the custom model and texture, and this README.

Released under the [MIT License](LICENSE). It covers only what was made for this mod, not the game's assets.
My Winter Car and its assets belong to Amistech Games. This is an unofficial fan-made mod.

---

## 日本語

レジの隣にカード端末を置き、銀行カードで支払えるようにする MSCLoader 用 MOD です。
作者: yukkuri__aoba (制作協力: Claude Opus 5.6)

ソースコード: https://github.com/yukkuri-aoba/MWC-CardPayments

### 必要なものと導入

1. My Winter Car 用の [MSCLoader](https://github.com/piotrulos/MSCModLoader) を入れる
2. `CardPayments.dll` をゲームの `Mods` フォルダに入れる

途中のセーブデータにも導入できます。削除するときは、その DLL を消してください。
この MOD がセーブデータに直接書き込むのは、ゲーム本来の暗証番号の項目だけです。口座残高と取引履歴は、ゲームが普段どおり保存します。

### 使い方

- **レジをクリック**: これまでどおり現金払い
- **カード端末をクリック**: カードを挿入 → 暗証番号 4 桁 → OK → 照会 → カード (または端末) をクリックして回収

暗証番号はキーボードの数字と Enter、または端末のキーをクリックして入力します。
`<` / BackSpace で 1 文字削除、`C` で全消去です (空の状態で `C` を押すと取り消し)。

支払いの途中で端末から離れると取り消しになります (すでに支払いが通っている場合を除く)。

支払いが済むと「ピピッ」と高い音が鳴ります。低い「ブー」は暗証番号違い・残高不足などの失敗です。

暗証番号と口座は ATM・給油機と共通です。まだ番号を決めていない場合は、最初に入力した番号が
そのまま登録されます (ゲーム本来の仕様)。支払いは ATM の取引履歴にも載ります。

| 場所 | 方式 |
|---|---|
| PSK 売店 / 郵便 / グリル / アラカルト | 合計が出てから端末へ |
| Fleetari、下水処理場 | 合計が出てから端末へ |
| Pub Nappo、車検場 | 先に端末でカードを通し、「OK / VALITSE (選択)」と出たら注文する |

パブと車検場は、注文した瞬間に支払いが済む作りのため順番が逆になっています。

フリーマーケットとレース会場の軽食テントは、ゲーム内で現金商売として描かれているため、標準では端末を置いていません。
設定でオンにすると使えます (下記)。

### 設定

MSCLoader の MOD 設定で変えられます。どれも標準ではオフで、ゲーム中に切り替えてもその場で反映されます。

| 項目 | 内容 |
|---|---|
| Print receipts for card payments | 端末にプリンターを付け、支払い後にレシートを印字する。クリックすると受け取れるが、取らなくてもよい |
| Card terminal at the flea market | フリーマーケットに端末を置く。合計が出てから端末へ |
| Card terminal at the race venue food tent | レース会場の軽食テントに端末を置く。先に端末でカードを通してから注文する |
| Log every card payment at the PSK store | PSK 売店でカード払いするたびに、`output_log.txt` に 1 行残す。不具合の報告用。商品が足りなかったときは、オフでも残す |

### 液晶の表示と日本語化

液晶の案内文は、すべてゲーム内の ATM・給油機にあるフィンランド語の文です。
日本語化 MOD にも対応しており、入っていれば自動で日本語になります。翻訳ファイルへの追記は不要です。
入っていなければ、原文のまま表示します。

| 原文 | 意味 |
|---|---|
| TERVETULOA! SYÖTÄ KORTTI, OLE HYVÄ | いらっしゃいませ。カードを挿入してください |
| NÄPPÄILE TUNNUSLUKU, LOPUKSI PAINA OK | 暗証番号を入力し、最後に OK を押してください |
| KORTTIA VARMENNETAAN / ODOTA, OLE HYVÄ | カードを確認しています / お待ちください |
| VALITSE | 選択 (この状態で注文するとカード払いになる) |
| OTA KORTTI | カードをお取りください |
| VÄÄRÄ TUNNUSLUKU / TILILLÄ EI KATETTA | 暗証番号が違います / 残高不足です |
| VIRHE, TAPAHTUMA KESKEYTETTY | エラー、取引は中断されました |

### ほかの MOD との併用

レジで独自の商品を売る MOD には、所持金が減ったかどうかで支払いを見分けるものがあります。
こうした MOD でも商品を受け取れるように、合計が出てから払う店では、カード払いの直前に所持金を代金分だけ増やし、引き落としと同時に元の額へ戻します。
画面の所持金表示は元の額のままです。所持金がマイナスになることはなく、実際に引かれるのは口座からだけです。

### 素材の内訳

配布する `CardPayments.dll` に、ゲームの素材は入っていません。ゲームの素材は、起動中のゲームから読み込んでその場で借りています。

**ゲームのもの (借りているだけで、同梱していない)**

| 要素 | ゲーム内での元の用途 |
|---|---|
| 端末の本体 (液晶とキーの付いた部分) | タクシーの決済端末 `taxi_cashmachine` |
| 銀行カード | ATM・給油機のカード `credit_card` |
| レシートプリンター (設定でオンのときだけ) | タクシーのプリンター `taxi_printer` |
| レシートの印刷柄 | タクシーのレシートの画像 |
| 液晶のフォント | 給油機の画面のフォント `VT323-Regular` |
| 音 | ATM の操作音とカード音、タクシーの印字音と紙をちぎる音、主人公の悪態。承認音と失敗音は ATM の音の高さを変えたもの |
| 液晶の案内文と操作案内 | ATM・給油機・タクシーにある文 |
| 会計、口座、暗証番号、取引履歴 | ゲーム本来の処理とデータ |
| 取引履歴に載る PSK の店名 | PSK の給油機のカード払いと同じ `PSKPerajarviAutom` |

**この MOD のために作ったもの**

| 要素 | 場所 |
|---|---|
| カード挿入口の付いたスタンド、売店用の支柱、プリンターの台 | `src/Resources/terminal.obj` |
| スタンドの表面、「PANKKIKORTTI」のラベル、キーの数字と色 | `src/Resources/terminal.png` |
| レシートの紙の形と、印字されて出てくる動き | `src/ReceiptPrinter.cs` |
| 端末の動作、カード払いの処理、日本語化 MOD との連携、設置場所 | `src/*.cs` |
| 取引履歴に載る PSK 以外の店名 (PubNappo、Katsastus など) | `src/Sites.cs` |

`terminal.obj` と `terminal.png` は `tools/build_model.py` が一から生成したもので、ゲームのファイルは加工していません。
スタンドの寸法とキーの位置は、ゲームの端末に合わせて測っています。ラベルとキーの文字は Arial Bold で描画した画像です。
スタンドの質感 (シェーダー) の設定は、ゲームの端末のものを実行時に複製して使います。

### ビルド

[.NET SDK](https://dotnet.microsoft.com/download) と、MSCLoader を入れたゲームが必要です。ゲーム側の DLL を参照してビルドするためで、それらの DLL はここには含めていません。

```
dotnet build src -c Release      # ゲームの場所が違うときは -p:GameDir="..." を付ける
python tools/build_model.py      # スタンドのモデルとテクスチャを作り直す (要 Pillow)
```

端末の位置は `src/Sites.cs` の `Offset` (レジからの距離 m) と `Yaw` (向き) で調整できます。

### クレジットとライセンス

- 作者: yukkuri__aoba
- 制作協力: Claude Opus 5.6 (Anthropic の AI)。コード、独自のモデルとテクスチャ、この README は Claude が生成しました。

[MIT License](LICENSE) で公開しています。対象はこの MOD のために作ったものだけで、ゲームの素材は含みません。
My Winter Car とその素材の権利は Amistech Games にあります。これは非公式のファンメイド MOD です。
