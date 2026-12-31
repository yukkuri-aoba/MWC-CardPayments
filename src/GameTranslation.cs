using System;
using System.Reflection;
using MSCLoader;
using UnityEngine;

namespace CardPayments
{
    /// <summary>
    /// 日本語化などの翻訳 MOD (MWC_Localization_Core) が入っていれば、給油機や ATM の画面と同じ翻訳処理に文字を通す。
    /// 入っていない、または作りが変わって呼び出せないときは何もしない (原文のまま表示される)。
    /// </summary>
    internal static class GameTranslation
    {
        private const string ModId = "MWC_Localization_Core";

        private static object translator;
        private static MethodInfo translate;
        private static TextMesh probe;

        public static void Init()
        {
            Mod localization = null;
            foreach (Mod mod in ModLoader.LoadedMods)
            {
                if (mod.ID == ModId && !mod.isDisabled)
                    localization = mod;
            }
            GameObject holder = new GameObject("CardTerminalTranslationProbe");
            holder.SetActive(false);
            Attach(localization, holder.AddComponent<TextMesh>());
        }

        internal static void Attach(object localization, TextMesh probeText)
        {
            probe = probeText;
            translator = null;
            if (localization == null)
                return;
            FieldInfo field = localization.GetType().GetField("translator", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            object value = field == null ? null : field.GetValue(localization);
            if (value == null)
                return;
            // TranslateAndApplyFont(TextMesh, string path, HashSet<TextMesh>)
            translate = value.GetType().GetMethod("TranslateAndApplyFont");
            if (translate != null && translate.GetParameters().Length == 3)
                translator = value;
        }

        /// <summary>訳文があれば文字とフォントを差し替えて true を返す。</summary>
        public static bool Apply(TextMesh text)
        {
            if (translator == null)
                return false;
            try
            {
                return (bool)translate.Invoke(translator, new object[] { text, "CardTerminal/LCD", null });
            }
            catch (Exception e)
            {
                translator = null; // 毎フレーム失敗し続けないようにする
                ModConsole.Warning("[Card Payments] Translation disabled: " + (e.InnerException ?? e).Message);
                return false;
            }
        }

        /// <summary>
        /// 同じ意味の文言のうち訳文があるものを選ぶ。操作案内 (GUIinteraction) の翻訳は翻訳 MOD が行うので、原文を返せばよい。
        /// ゲームの更新で CREDIT CARD から BANK CARD に変わったが、翻訳側が古い表記のままの場合があるため。
        /// </summary>
        public static string Choose(params string[] candidates)
        {
            foreach (string candidate in candidates)
            {
                probe.text = candidate;
                if (Apply(probe))
                    return candidate;
            }
            return candidates[0];
        }
    }
}
