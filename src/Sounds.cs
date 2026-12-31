using UnityEngine;

namespace CardPayments
{
    /// <summary>端末の音。すべてゲーム内の音源 (ATM・タクシーのレシートプリンター) を使う。</summary>
    internal static class Sounds
    {
        public static void Key(Transform at) { Play(at, "HouseFoley", "atm_beep2", 1f, null); }
        public static void Card(Transform at) { Play(at, "HouseFoley", "atm_insertcard", 1f, null); }

        // 高い音は成功、低い音は失敗。キー音 (約 1.5 kHz) と聞き分けられる高さにずらす
        public static void Success(Transform at) { Play(at, "HouseFoley", "atm_beep2", 1f, 1.4f); }
        public static void Failure(Transform at) { Play(at, "HouseFoley", "atm_beep", 1f, 0.7f); }

        public static void Print(Transform at) { Play(at, "CarFoley", "taxi_printer", 0.75f, null); }
        public static void Tear(Transform at) { Play(at, "CarFoley", "taxi_printer_rip", 0.75f, null); }

        /// <summary>残高不足のときの主人公の悪態。現金が足りないときと同じ。</summary>
        public static void Swear(Transform at) { Play(at, "Swearing", null, 1f, null); }

        private static void Play(Transform at, string group, string variation, float volume, float? pitch)
        {
            MasterAudio.PlaySound3DAtTransform(group, at, volume, pitch, 0f, variation);
        }
    }
}
