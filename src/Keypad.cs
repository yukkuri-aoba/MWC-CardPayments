using UnityEngine;

namespace CardPayments
{
    /// <summary>本体メッシュ (taxi_cashmachine) のキー配置。印字は tools/build_model.py の KEYS と揃えること。</summary>
    internal static class Keypad
    {
        public const char Clear = 'C';
        public const char Delete = '<';
        public const char Ok = 'K';
        public const char None = '\0';

        private static readonly string[] Rows = { "123C", "456<", "789\0", "\0" + "0\0K" };

        // 本体ローカル座標 (m)。キー中心の間で等分した当たり判定にして、隙間を狙っても反応するようにする
        private static readonly float[] ColumnEdges = { 0.0250f, 0.0121f, 0.0000f, -0.0121f, -0.0250f };
        private static readonly float[] RowEdges = { 0.0155f, 0.0048f, -0.0063f, -0.0173f, -0.0285f };

        public static char KeyAt(Vector3 local)
        {
            if (local.x < 0.010f) // 裏側や側面
                return None;
            int column = Cell(ColumnEdges, local.y), row = Cell(RowEdges, local.z);
            return column < 0 || row < 0 ? None : Rows[row][column];
        }

        public static string Label(char key)
        {
            switch (key)
            {
                case Ok: return "OK";
                default: return key.ToString();
            }
        }

        private static int Cell(float[] edges, float value)
        {
            for (int i = 0; i < edges.Length - 1; i++)
            {
                if (value <= edges[i] && value > edges[i + 1])
                    return i;
            }
            return -1;
        }
    }
}
