using UnityEngine;

namespace CardPayments
{
    /// <summary>支払いが済んだことを「ピピッ」と知らせる。設定でオンにすると、続けてレシートも印字する。</summary>
    internal sealed class ReceiptPrinter
    {
        private const float SecondBeep = 0.17f, PrintStart = 0.55f, PrintTime = 2.6f; // 印字音は約 2.8 秒
        private const float Width = 0.058f, Length = 0.065f;
        private const int Lines = 13, Segments = 6;

        // taxi_printer の排紙口 (プリンターのローカル座標。+X が表、+Z が上、+Y が客から見て左)
        private static readonly Vector3 Slot = new Vector3(0.0027f, -0.0092f, -0.0050f);

        private readonly Transform terminal;
        private readonly GameObject unit;
        private readonly Transform body;
        private readonly Mesh paper;
        private readonly Renderer paperRenderer;
        private readonly BoxCollider paperCollider;
        private readonly Vector3[] vertices = new Vector3[4 * (Segments + 1)];
        private readonly Vector2[] uv = new Vector2[4 * (Segments + 1)];

        private bool installed = true;
        private bool running;
        private float time;
        private int printedLines;

        public Collider PaperCollider { get { return paperCollider; } }

        /// <param name="terminal">承認音を鳴らす位置。</param>
        /// <param name="unit">プリンターと台をまとめたもの。レシートを使わないときは丸ごと外す。</param>
        public ReceiptPrinter(Transform terminal, GameObject unit, Transform printer, Material material)
        {
            this.terminal = terminal;
            this.unit = unit;
            body = printer;
            GameObject go = new GameObject("Receipt");
            go.transform.SetParent(printer, false);
            go.transform.localPosition = Slot;
            // 紙は「+Y が上、-Z が客側」で作るので、プリンターの向きに合わせる
            go.transform.localRotation = Quaternion.LookRotation(Vector3.left, Vector3.forward);

            paper = new Mesh { name = "receipt" };
            paper.MarkDynamic();
            Shape(Length, vertices, uv);
            paper.vertices = vertices;
            paper.uv = uv;
            paper.normals = Normals();
            paper.triangles = Triangles();
            paper.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = paper;
            paperRenderer = go.AddComponent<MeshRenderer>();
            paperRenderer.sharedMaterial = material;

            paperCollider = go.AddComponent<BoxCollider>();
            paperCollider.center = new Vector3(0f, -0.002f, -Length / 2f);
            paperCollider.size = new Vector3(Width, 0.014f, Length);
            paperCollider.isTrigger = true;
            Clear();
        }

        /// <summary>設定の変更をその場で反映する。</summary>
        public void SetInstalled(bool value)
        {
            if (installed == value)
                return;
            Clear();
            installed = value;
            unit.SetActive(value);
        }

        public void Start()
        {
            Clear();
            running = true;
            Sounds.Success(terminal);
        }

        public void Tick(float deltaTime)
        {
            if (!running)
                return;
            float before = time;
            time += deltaTime;
            if (before < SecondBeep && time >= SecondBeep)
                Sounds.Success(terminal);
            if (!installed)
            {
                running = time < SecondBeep;
                return;
            }
            if (before < PrintStart && time >= PrintStart)
                Sounds.Print(body);
            if (time < PrintStart)
                return;

            int lines = Mathf.Min(Lines, 1 + (int)((time - PrintStart) / PrintTime * Lines));
            if (lines == printedLines)
                return;
            printedLines = lines;
            Shape(Length * lines / Lines, vertices, uv);
            paper.vertices = vertices;
            paper.uv = uv;
            paperRenderer.enabled = true;
            if (lines == Lines)
            {
                running = false;
                paperCollider.enabled = true;
            }
        }

        /// <summary>レシートをちぎって受け取る。</summary>
        public void Take()
        {
            if (paperCollider.enabled)
                Sounds.Tear(body);
            Clear();
        }

        public void Clear()
        {
            running = false;
            time = 0f;
            printedLines = 0;
            paperRenderer.enabled = false;
            paperCollider.enabled = false;
        }

        /// <summary>排紙口から length だけ出た紙の形。先端が少し垂れる。</summary>
        internal static void Shape(float length, Vector3[] vertices, Vector2[] uv)
        {
            for (int i = 0; i <= Segments; i++)
            {
                float s = length * i / Segments;
                float y = 0.06f * s - 3.2f * s * s;
                // ゲームのレシート (taxi_ticket) の印刷面。先端から順に出てくるようにずらす
                float u = 0.063f + (length - s) / 0.120f * 0.062f;
                for (int side = 0; side < 2; side++)
                {
                    int k = 4 * i + 2 * side;
                    vertices[k] = new Vector3(-Width / 2f, y, -s);
                    vertices[k + 1] = new Vector3(Width / 2f, y, -s);
                    // 裏面は余白の部分を使う
                    uv[k] = side == 0 ? new Vector2(u, 0.656f) : new Vector2(0.1215f, 0.653f);
                    uv[k + 1] = side == 0 ? new Vector2(u, 0.625f) : new Vector2(0.1215f, 0.653f);
                }
            }
        }

        internal static int[] Triangles()
        {
            int[] t = new int[12 * Segments];
            for (int i = 0; i < Segments; i++)
            {
                int a = 4 * i, n = a + 4;
                int[] quad = { a, a + 1, n, a + 1, n + 1, n, a + 2, n + 2, a + 3, a + 3, n + 2, n + 3 };
                quad.CopyTo(t, 12 * i);
            }
            return t;
        }

        private static Vector3[] Normals()
        {
            Vector3[] n = new Vector3[4 * (Segments + 1)];
            for (int i = 0; i < n.Length; i++)
                n[i] = i % 4 < 2 ? Vector3.up : Vector3.down;
            return n;
        }
    }
}
