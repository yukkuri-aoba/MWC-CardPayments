using UnityEngine;

namespace CardPayments
{
    /// <summary>端末の液晶。上段に金額や入力欄 (翻訳しない)、残りに案内文 (翻訳する) を出す。</summary>
    internal sealed class LcdScreen
    {
        // 液晶の窓は 37.0 x 13.2 mm (本体ローカル座標、中心は z = 49.9 mm)
        private const float Width = 0.0352f, Height = 0.0124f, ValueHeight = 0.0042f;
        private const float CenterZ = 0.0499f, SurfaceX = 0.0138f;

        private readonly TextMesh value, message;
        private readonly Material messageMaterial;
        private readonly Font font;
        private string shownValue, shownMessage;

        public LcdScreen(Transform handheld, TerminalAssets assets)
        {
            font = assets.LcdFont;
            value = Create("LCDValue", handheld, assets.LcdMaterial);
            message = Create("LCDMessage", handheld, assets.LcdMaterial);
            // 翻訳時にフォント画像ごと差し替わるので、端末ごとに専用のマテリアルを持たせる。
            // 翻訳 MOD も Renderer.material を使うため、ここで一度複製しておけば以後は増えない
            messageMaterial = message.GetComponent<Renderer>().material;
        }

        private TextMesh Create(string name, Transform parent, Material material)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localRotation = Quaternion.LookRotation(Vector3.left, Vector3.forward);
            TextMesh text = go.AddComponent<TextMesh>();
            text.font = font;
            text.anchor = TextAnchor.MiddleCenter;
            text.alignment = TextAlignment.Center;
            text.richText = false;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return text;
        }

        /// <param name="titleOnly">案内文の 1 行目だけを出す。</param>
        public void Show(string valueText, string messageText, bool titleOnly)
        {
            string key = titleOnly ? messageText + "\0" : messageText;
            if (shownValue == valueText && shownMessage == key)
                return;
            bool layoutChanged = shownMessage != key || string.IsNullOrEmpty(shownValue) != string.IsNullOrEmpty(valueText);
            shownValue = valueText;
            shownMessage = key;

            bool hasValue = !string.IsNullOrEmpty(valueText);
            value.text = "";
            if (hasValue)
                Place(value, valueText, CenterZ + (Height - ValueHeight) / 2f, ValueHeight);
            if (!layoutChanged)
                return;

            message.font = font;
            messageMaterial.mainTexture = font.material.mainTexture;
            message.text = messageText;
            GameTranslation.Apply(message);

            string text = message.text.Trim();
            if (titleOnly && text.IndexOf('\n') > 0)
                text = text.Substring(0, text.IndexOf('\n'));
            if (hasValue)
                Place(message, text, CenterZ - ValueHeight / 2f, Height - ValueHeight);
            else
                Place(message, text, CenterZ, Height);
        }

        private void Place(TextMesh target, string text, float z, float height)
        {
            Font current = target.font;
            // 給油機のフォント (VT323) は行間が広めなので詰める
            float spacing = current == font ? 0.85f : 1f;
            float lineHeight = current.lineHeight > 0 ? current.lineHeight : Mathf.Max(1, current.fontSize);
            if (current.dynamic)
                current.RequestCharactersInTexture(text);
            float scale;
            string fitted = TextFitter.Fit(text, Width, height, lineHeight, spacing, c => Advance(current, c, lineHeight), out scale);
            target.lineSpacing = spacing;
            target.characterSize = scale * 10f;
            target.transform.localPosition = new Vector3(SurfaceX, 0f, z);
            target.text = fitted;
        }

        private static float Advance(Font font, char c, float lineHeight)
        {
            CharacterInfo info;
            if (font.GetCharacterInfo(c, out info))
                return info.advance;
            return c < '\u2E80' ? lineHeight / 2f : lineHeight;
        }
    }
}
