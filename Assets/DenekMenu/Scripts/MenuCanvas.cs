using System.Collections.Generic;
using UnityEngine;

namespace DenekMenuKit
{
    // Menü için küçük yazılım tuvali: 480x270 doğal çözünürlükte piksel çizer, Texture2D'ye yükler.
    // Koordinatlar sol üstten (y aşağı). Renkler alfa ile karıştırılır.
    public class MenuCanvas
    {
        public readonly int W, H;
        public readonly Texture2D Tex;
        readonly Color32[] px;

        // ---- yazı tipi (font_1: oyunun piksel fontu) ----
        [System.Serializable] class G { public string c; public int x, y, w, adv; }
        [System.Serializable] class GL { public int rows, density; public G[] glyphs; }
        static Color32[] fpx; static int ftw, fth, frows;
        static readonly Dictionary<char, G> fmap = new Dictionary<char, G>();

        public MenuCanvas(int w, int h)
        {
            W = w; H = h;
            px = new Color32[w * h];
            Tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "DenekMenuCanvas" };
            if (fpx == null) LoadFont();
        }

        static void LoadFont()
        {
            var tex = Resources.Load<Texture2D>("DenekMenu/font_1");
            var gl = JsonUtility.FromJson<GL>(Resources.Load<TextAsset>("DenekMenu/font_1").text);
            frows = gl.rows; ftw = tex.width; fth = tex.height;
            fpx = tex.GetPixels32();
            fmap.Clear();
            foreach (var g in gl.glyphs) if (!string.IsNullOrEmpty(g.c)) fmap[g.c[0]] = g;
        }

        public static Color32 Hex(string h, byte a = 255)
        {
            Color c; ColorUtility.TryParseHtmlString(h, out c);
            Color32 k = c; k.a = a; return k;
        }

        public void Clear(Color32 c) { for (int i = 0; i < px.Length; i++) px[i] = c; }
        // alanı tamamen saydam yapar
        public void Hole(int x0, int y0, int x1, int y1)
        {
            for (int y = Mathf.Max(0, y0); y <= Mathf.Min(H - 1, y1); y++)
                for (int x = Mathf.Max(0, x0); x <= Mathf.Min(W - 1, x1); x++) px[(H - 1 - y) * W + x] = new Color32(0, 0, 0, 0);
        }
        public void Upload() { Tex.SetPixels32(px); Tex.Apply(false); }

        public void P(int x, int y, Color32 c)
        {
            if (x < 0 || y < 0 || x >= W || y >= H || c.a == 0) return;
            int i = (H - 1 - y) * W + x;
            if (c.a == 255) { px[i] = c; return; }
            var d = px[i]; int a = c.a, ia = 255 - a;
            int oa = a + d.a * ia / 255;
            if (oa == 0) { px[i] = new Color32(0, 0, 0, 0); return; }
            px[i] = new Color32(
                (byte)((c.r * a + d.r * d.a * ia / 255) / oa),
                (byte)((c.g * a + d.g * d.a * ia / 255) / oa),
                (byte)((c.b * a + d.b * d.a * ia / 255) / oa),
                (byte)oa);
        }

        // sınırlar dahil dikdörtgen
        public void Rect(int x0, int y0, int x1, int y1, Color32 c)
        {
            if (x1 < x0) { var t = x0; x0 = x1; x1 = t; }
            if (y1 < y0) { var t = y0; y0 = y1; y1 = t; }
            x0 = Mathf.Max(0, x0); y0 = Mathf.Max(0, y0); x1 = Mathf.Min(W - 1, x1); y1 = Mathf.Min(H - 1, y1);
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) P(x, y, c);
        }
        public void Box(int x0, int y0, int x1, int y1, Color32 c)
        {
            Line(x0, y0, x1, y0, c); Line(x0, y1, x1, y1, c);
            Line(x0, y0 + 1, x0, y1 - 1, c); Line(x1, y0 + 1, x1, y1 - 1, c);
        }
        public void RectOut(int x0, int y0, int x1, int y1, Color32 fill, Color32 edge) { Rect(x0, y0, x1, y1, fill); Box(x0, y0, x1, y1, edge); }

        public void Line(int x0, int y0, int x1, int y1, Color32 c)
        {
            int dx = Mathf.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1, dy = -Mathf.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1, err = dx + dy;
            while (true)
            {
                P(x0, y0, c);
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }

        // dışbükey/basit çokgen doldurma (piksel merkezi içerideyse) + kenarlar
        public void Poly(Vector2[] pts, Color32 fill, Color32? edge = null)
        {
            float minx = float.MaxValue, miny = float.MaxValue, maxx = float.MinValue, maxy = float.MinValue;
            foreach (var p in pts) { minx = Mathf.Min(minx, p.x); miny = Mathf.Min(miny, p.y); maxx = Mathf.Max(maxx, p.x); maxy = Mathf.Max(maxy, p.y); }
            for (int y = Mathf.FloorToInt(miny); y <= Mathf.CeilToInt(maxy); y++)
                for (int x = Mathf.FloorToInt(minx); x <= Mathf.CeilToInt(maxx); x++)
                    if (Inside(pts, x + 0.5f, y + 0.5f)) P(x, y, fill);
            var ec = edge ?? fill;
            for (int i = 0; i < pts.Length; i++)
            {
                var a = pts[i]; var b = pts[(i + 1) % pts.Length];
                Line(Mathf.RoundToInt(a.x), Mathf.RoundToInt(a.y), Mathf.RoundToInt(b.x), Mathf.RoundToInt(b.y), ec);
            }
        }
        static bool Inside(Vector2[] p, float x, float y)
        {
            bool c = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                if (((p[i].y > y) != (p[j].y > y)) && (x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x)) c = !c;
            return c;
        }

        public void Disc(int x0, int y0, int x1, int y1, Color32 c)
        {
            float cx = (x0 + x1) / 2f, cy = (y0 + y1) / 2f, rx = (x1 - x0) / 2f + 0.5f, ry = (y1 - y0) / 2f + 0.5f;
            for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
            {
                float u = (x - cx) / rx, v = (y - cy) / ry;
                if (u * u + v * v <= 1.05f) P(x, y, c);
            }
        }

        // ---- yazı ----
        static G Glyph(char ch)
        {
            if (fmap.TryGetValue(ch, out var g)) return g;
            return fmap.TryGetValue(' ', out g) ? g : null;
        }
        public static int TW(string s, int sc = 1)
        {
            if (fpx == null) LoadFont();
            int w = 0; foreach (var ch in s) { var g = Glyph(ch); if (g != null) w += g.adv; }
            return w * sc;
        }
        void PutText(int x, int y, string s, Color32 col, int sc)
        {
            int cx = x;
            foreach (var ch in s)
            {
                var g = Glyph(ch); if (g == null) continue;
                for (int gy = 0; gy < frows; gy++)
                    for (int gx = 0; gx < g.w; gx++)
                    {
                        int sxp = g.x + gx, syp = g.y + gy;              // font png'de sol üstten
                        var fp = fpx[(fth - 1 - syp) * ftw + sxp];
                        if (fp.a < 128) continue;
                        if (sc == 1) P(cx + gx, y + gy, col);
                        else for (int yy = 0; yy < sc; yy++) for (int xx = 0; xx < sc; xx++) P(cx + gx * sc + xx, y + gy * sc + yy, col);
                    }
                cx += g.adv * sc;
            }
        }
        public void Text(int x, int y, string s, Color32 col, int sc = 1, Color32? outline = null)
        {
            if (outline.HasValue)
            {
                var o = outline.Value;
                for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) if (dx != 0 || dy != 0) PutText(x + dx, y + dy, s, o, sc);
            }
            PutText(x, y, s, col, sc);
        }
    }
}
