using System;
using System.Collections.Generic;

namespace CardPayments
{
    /// <summary>訳文の長さやフォントが変わっても液晶の枠に収まるよう、折り返しと文字サイズを決める。</summary>
    internal static class TextFitter
    {
        private const float MaxLine = 0.0050f, MinLine = 0.0012f, Step = 0.0001f; // 行の高さ (m)
        /// <summary>語の途中で折り返せば文字を大きくできる場合でも、この割合までは切れ目のよい方を選ぶ。</summary>
        private const float NaturalPreference = 0.7f;
        private const string NoLineStart = "、。，．・：；？！）」』】ーっゃゅょッャュョ,.:;?!)";

        /// <param name="width">1 文字の送り幅 (px)</param>
        /// <param name="lineHeight">フォントの行の高さ (px)</param>
        /// <param name="lineSpacing">TextMesh.lineSpacing</param>
        /// <param name="scale">決定した倍率 (m / px)。TextMesh.characterSize はこの 10 倍。</param>
        public static string Fit(string text, float boxWidth, float boxHeight, float lineHeight, float lineSpacing, Func<char, float> width, out float scale)
        {
            float naturalScale;
            string natural = Fit(text, boxWidth, boxHeight, lineHeight, lineSpacing, width, true, out naturalScale);
            string any = Fit(text, boxWidth, boxHeight, lineHeight, lineSpacing, width, false, out scale);
            if (natural == null || naturalScale < scale * NaturalPreference)
                return any ?? text;
            scale = naturalScale;
            return natural;
        }

        private static string Fit(string text, float boxWidth, float boxHeight, float lineHeight, float lineSpacing, Func<char, float> width, bool naturalOnly, out float scale)
        {
            List<string> lines = new List<string>();
            for (float line = MaxLine; line > MinLine; line -= Step)
            {
                scale = line / lineHeight;
                if (Wrap(text, boxWidth / scale, width, naturalOnly, lines) && lines.Count * line * lineSpacing <= boxHeight)
                    return string.Join("\n", lines.ToArray());
            }
            scale = MinLine / lineHeight;
            return null;
        }

        /// <summary>幅に収まるよう折り返す。1 単語だけで幅を超えるなら false。空行は詰める。</summary>
        private static bool Wrap(string text, float maxWidth, Func<char, float> width, bool naturalOnly, List<string> lines)
        {
            lines.Clear();
            foreach (string raw in text.Split('\n'))
            {
                string paragraph = raw.Trim();
                int start = 0, lastBreak = 0;
                float used = 0f;
                for (int i = 0; i < paragraph.Length; i++)
                {
                    if (i > start && CanBreak(paragraph[i - 1], paragraph[i], naturalOnly))
                        lastBreak = i;
                    used += width(paragraph[i]);
                    if (used <= maxWidth || paragraph[i] == ' ')
                        continue;
                    if (lastBreak <= start)
                        return false;
                    lines.Add(paragraph.Substring(start, lastBreak - start).Trim());
                    start = lastBreak;
                    used = 0f;
                    for (int k = start; k <= i; k++)
                        used += width(paragraph[k]);
                    if (used > maxWidth)
                        return false;
                }
                if (start < paragraph.Length)
                    lines.Add(paragraph.Substring(start).Trim());
            }
            return true;
        }

        private static bool CanBreak(char before, char after, bool naturalOnly)
        {
            if (before == ' ' || before == '、' || before == '。')
                return true;
            if (naturalOnly)
                return false;
            return (IsCjk(before) || IsCjk(after)) && after != ' ' && NoLineStart.IndexOf(after) < 0;
        }

        private static bool IsCjk(char c)
        {
            return c >= '\u2E80' && c < '\uFB00' || c >= '\uFF00';
        }
    }
}
