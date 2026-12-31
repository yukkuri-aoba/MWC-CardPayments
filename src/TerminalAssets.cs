using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using UnityEngine;

namespace CardPayments
{
    /// <summary>端末の見た目。本体・カード・液晶フォントはゲーム内の素材を借り、スタンドとキー印字だけ自前のモデルを使う。</summary>
    internal sealed class TerminalAssets
    {
        public Mesh HandheldMesh, CardMesh, PrinterMesh, StandMesh, PoleMesh, TowerMesh;
        public Material HandheldMaterial, CardMaterial, StandMaterial, LcdMaterial;
        public Font LcdFont;

        // terminal.obj の "#@" 行: 本体の倍率・傾き・位置と、プリンターの位置
        public float HandheldScale, HandheldTilt;
        public Vector3 HandheldPosition, PrinterPosition;

        public static TerminalAssets Load()
        {
            TerminalAssets a = new TerminalAssets();
            a.BorrowFromGame();
            a.LoadStand();
            return a;
        }

        private void BorrowFromGame()
        {
            Material lcd = null;
            foreach (MeshFilter filter in Resources.FindObjectsOfTypeAll<MeshFilter>())
            {
                Mesh mesh = filter.sharedMesh;
                if (mesh == null)
                    continue;
                if (HandheldMesh == null && mesh.name == "taxi_cashmachine")
                {
                    // タクシーの決済端末。液晶の文字 (子の LCD) も参考にする
                    Transform text = filter.transform.Find("LCD");
                    if (text == null)
                        continue;
                    HandheldMesh = mesh;
                    HandheldMaterial = filter.GetComponent<Renderer>().sharedMaterial;
                    lcd = text.GetComponent<Renderer>().sharedMaterial;
                }
                else if (PrinterMesh == null && mesh.name == "taxi_printer")
                {
                    PrinterMesh = mesh; // マテリアルは本体と共通
                }
                else if (CardMesh == null && mesh.name == "credit_card")
                {
                    CardMesh = mesh;
                    CardMaterial = filter.GetComponent<Renderer>().sharedMaterial;
                }
            }
            if (HandheldMesh == null || CardMesh == null || PrinterMesh == null)
                throw new Exception("taxi_cashmachine / credit_card / taxi_printer");

            foreach (Font font in Resources.FindObjectsOfTypeAll<Font>())
            {
                if (font.name == "VT323-Regular") // 給油機の画面と同じフォント
                    LcdFont = font;
            }
            if (LcdFont == null)
                throw new Exception("VT323-Regular");

            // 給油機側のフォントマテリアルは壁越しに見えてしまうので、タクシーの液晶のものにフォント画像だけ差し替える
            LcdMaterial = new Material(lcd);
            LcdMaterial.mainTexture = LcdFont.material.mainTexture;
        }

        private void LoadStand()
        {
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGB24, true);
            texture.LoadImage(ReadResource("terminal.png"));
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.anisoLevel = 4;

            StandMaterial = new Material(HandheldMaterial);
            StandMaterial.mainTexture = texture;
            if (StandMaterial.HasProperty("_SpecGlossMap"))
            {
                StandMaterial.SetTexture("_SpecGlossMap", null);
                StandMaterial.DisableKeyword("_SPECGLOSSMAP");
            }

            using (StreamReader reader = new StreamReader(new MemoryStream(ReadResource("terminal.obj"))))
                ParseObj(reader);
        }

        private void ParseObj(TextReader reader)
        {
            List<Vector3> v = new List<Vector3>();
            List<Vector2> vt = new List<Vector2>();
            Dictionary<string, List<int>> objects = new Dictionary<string, List<int>>();
            List<int> current = null;
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                string[] t = line.Split(' ');
                switch (t[0])
                {
                    case "#@":
                        if (t[1] == "printer")
                        {
                            PrinterPosition = new Vector3(F(t[2]), F(t[3]), F(t[4]));
                            break;
                        }
                        HandheldScale = F(t[2]);
                        HandheldTilt = F(t[3]);
                        HandheldPosition = new Vector3(F(t[4]), F(t[5]), F(t[6]));
                        break;
                    case "o":
                        objects[t[1]] = current = new List<int>();
                        break;
                    case "v":
                        v.Add(new Vector3(-F(t[1]), F(t[2]), F(t[3]))); // OBJ は右手系なので X を戻す
                        break;
                    case "vt":
                        vt.Add(new Vector2(F(t[1]), F(t[2])));
                        break;
                    case "f": // 頂点と UV は 1 対 1 で書き出している。巻き順も戻す
                        current.Add(Index(t[1]));
                        current.Add(Index(t[3]));
                        current.Add(Index(t[2]));
                        break;
                }
            }
            StandMesh = BuildMesh("terminal_stand", v, vt, objects["terminal_stand"]);
            PoleMesh = BuildMesh("terminal_pole", v, vt, objects["terminal_pole"]);
            TowerMesh = BuildMesh("terminal_tower", v, vt, objects["terminal_tower"]);
        }

        private static Mesh BuildMesh(string name, List<Vector3> v, List<Vector2> vt, List<int> indices)
        {
            Dictionary<int, int> map = new Dictionary<int, int>();
            List<Vector3> vertices = new List<Vector3>();
            List<Vector2> uv = new List<Vector2>();
            int[] triangles = new int[indices.Count];
            for (int i = 0; i < triangles.Length; i++)
            {
                int local;
                if (!map.TryGetValue(indices[i], out local))
                {
                    map[indices[i]] = local = vertices.Count;
                    vertices.Add(v[indices[i]]);
                    uv.Add(vt[indices[i]]);
                }
                triangles[i] = local;
            }
            Mesh mesh = new Mesh { name = name, vertices = vertices.ToArray(), uv = uv.ToArray(), triangles = triangles };
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static int Index(string token)
        {
            return int.Parse(token.Substring(0, token.IndexOf('/')), CultureInfo.InvariantCulture) - 1;
        }

        private static float F(string s)
        {
            return float.Parse(s, CultureInfo.InvariantCulture);
        }

        private static byte[] ReadResource(string name)
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                byte[] data = new byte[stream.Length];
                int read = 0;
                while (read < data.Length)
                    read += stream.Read(data, read, data.Length - read);
                return data;
            }
        }
    }
}
