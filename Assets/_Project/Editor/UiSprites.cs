using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Sudoku.EditorTools
{
    /// <summary>
    /// 둥근 모서리(9-slice) / 부드러운 그림자 스프라이트를 코드로 생성해 Assets/_Project/Art/UI 에 PNG로 저장한다.
    /// 기본 UISprite 와 달리 반지름이 정확히 N(캔버스 단위)이라 디자인이 일정하다. 이미 있으면 재사용한다.
    /// </summary>
    public static class UiSprites
    {
        const string Dir = "Assets/_Project/Art/UI";

        public static Sprite Round(int radius) => GetOrCreate("round_" + radius, radius * 2 + 2, radius, () => RoundAlpha(radius * 2 + 2, radius));
        /// <summary>완전한 원(256px, 9-slice 없음). Image.type = Simple 로 사용.</summary>
        public static Sprite Circle() => GetOrCreate("circle_256", 256, 0, () => RoundAlpha(256, 128));
        public static Sprite Shadow(int radius, int blur) =>
            GetOrCreate($"shadow_{radius}_{blur}", (radius + blur) * 2 + 2, radius + blur, () => ShadowAlpha((radius + blur) * 2 + 2, radius, blur));

        // ───────── 순수 픽셀 함수 (테스트 가능) ─────────
        /// <summary>size×size 에 반지름 r 의 둥근 사각형(가장자리 안티앨리어싱). inset 만큼 안쪽으로 줄여 그린다.</summary>
        public static float[] RoundRect(int size, int r, float inset = 0f)
        {
            var a = new float[size * size]; float c = size / 2f, h = size / 2f - inset;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float px = Math.Abs(x + 0.5f - c) - (h - r), py = Math.Abs(y + 0.5f - c) - (h - r);
                    float ox = Math.Max(px, 0f), oy = Math.Max(py, 0f);
                    float d = (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(px, py), 0f) - r;
                    a[y * size + x] = Math.Min(1f, Math.Max(0f, 0.5f - d));
                }
            return a;
        }

        public static byte[] RoundAlpha(int size, int r) => ToBytes(RoundRect(size, r));

        /// <summary>둥근 사각형을 blur 만큼 안쪽에 그리고 가우시안 블러 → 부드러운 그림자.</summary>
        public static byte[] ShadowAlpha(int size, int r, int blur)
        {
            var a = RoundRect(size, r, inset: blur); float sigma = Math.Max(0.5f, blur / 2f);
            int k = blur; var kernel = new float[2 * k + 1]; float sum = 0;
            for (int i = -k; i <= k; i++) { kernel[i + k] = (float)Math.Exp(-(i * i) / (2 * sigma * sigma)); sum += kernel[i + k]; }
            for (int i = 0; i < kernel.Length; i++) kernel[i] /= sum;
            var tmp = new float[a.Length];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++) { float v = 0; for (int i = -k; i <= k; i++) { int xx = x + i; if (xx >= 0 && xx < size) v += a[y * size + xx] * kernel[i + k]; } tmp[y * size + x] = v; }
            var outp = new float[a.Length];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++) { float v = 0; for (int i = -k; i <= k; i++) { int yy = y + i; if (yy >= 0 && yy < size) v += tmp[yy * size + x] * kernel[i + k]; } outp[y * size + x] = v; }
            return ToBytes(outp);
        }

        static byte[] ToBytes(float[] a) { var b = new byte[a.Length]; for (int i = 0; i < a.Length; i++) b[i] = (byte)Math.Round(Math.Min(1f, Math.Max(0f, a[i])) * 255f); return b; }

        // ───────── 에셋 생성 ─────────
        static void EnsureDir()
        {
            foreach (var p in new[] { "Assets/_Project", "Assets/_Project/Art", Dir })
                if (!AssetDatabase.IsValidFolder(p)) AssetDatabase.CreateFolder(System.IO.Path.GetDirectoryName(p).Replace('\\', '/'), System.IO.Path.GetFileName(p));
        }

        static Sprite GetOrCreate(string name, int size, int border, Func<byte[]> alpha)
        {
            string path = Dir + "/" + name + ".png";
            var existing = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (existing != null) return existing;

            EnsureDir();
            var a = alpha(); var px = new Color32[a.Length];
            for (int i = 0; i < a.Length; i++) px[i] = new Color32(255, 255, 255, a[i]);          // 흰색 + 알파 → Image.color 로 색 지정
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(px); tex.Apply();
            File.WriteAllBytes(Path.Combine(Directory.GetCurrentDirectory(), path), tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);

            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.textureType = TextureImporterType.Sprite; ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = 100f; ti.spriteBorder = new Vector4(border, border, border, border);
            ti.alphaIsTransparency = true; ti.mipmapEnabled = false; ti.filterMode = FilterMode.Bilinear;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
