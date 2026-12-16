using System;
using System.IO;
using UnityEditor;
using UnityEngine;

public static class SkyfoldGemini
{
    const string Root = "Assets/Art/Skyfold";
    static readonly string[] Names = { "Fighter_Jet", "Fighter_Hover", "Carrier" };

    public static void Run()
    {
        var args = Environment.GetCommandLineArgs();
        int i = Array.IndexOf(args, "-geminiImage");
        if (i < 0 || i + 1 >= args.Length) throw new ArgumentException("Missing -geminiImage");
        var originals = new Material[Names.Length];
        for (int j = 0; j < Names.Length; j++)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>($"{Root}/Materials/SKY_{Names[j]}.mat");
            if (!m || m.shader.name != "Universal Render Pipeline/Lit" ||
                !m.GetTexture("_BaseMap") || m.GetTexture("_DetailAlbedoMap") ||
                m.GetTexture("_DetailMask") || m.GetTexture("_DetailNormalMap"))
                throw new InvalidOperationException("Check source material " + Names[j]);
            originals[j] = m;
        }

        var input = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
        Texture2D detail;
        try
        {
            if (!ImageConversion.LoadImage(input, File.ReadAllBytes(args[i + 1])) ||
                input.width != input.height || input.width < 256 || input.width > 4096)
                throw new ArgumentException("Expected square PNG/JPG, 256 to 4096 px");
            detail = Extract(input);
        }
        finally { UnityEngine.Object.DestroyImmediate(input); }

        string guid = AssetDatabase.CreateFolder(Root, "Gemini_" + Guid.NewGuid().ToString("N"));
        string folder = AssetDatabase.GUIDToAssetPath(guid);
        if (string.IsNullOrEmpty(folder)) throw new IOException("Cannot create output folder");
        Debug.Log("Skyfold output " + folder);
        AssetDatabase.CreateAsset(detail, folder + "/Detail.asset");
        for (int j = 0; j < Names.Length; j++)
        {
            var copy = new Material(originals[j]) { name = "SKY_" + Names[j] + "_Gemini" };
            copy.SetTexture("_DetailAlbedoMap", detail);
            copy.SetTextureScale("_DetailAlbedoMap", Vector2.one * (j == 2 ? 2 : 1));
            copy.SetTextureOffset("_DetailAlbedoMap", Vector2.zero);
            copy.SetFloat("_DetailAlbedoMapScale", 0.08f);
            copy.DisableKeyword("_DETAIL_MULX2");
            copy.EnableKeyword("_DETAIL_SCALED");
            AssetDatabase.CreateAsset(copy, folder + "/" + copy.name + ".mat");
            if (!AssetDatabase.Contains(copy) || copy.GetTexture("_DetailAlbedoMap") != detail ||
                !copy.IsKeywordEnabled("_DETAIL_SCALED"))
                throw new IOException("Check output " + copy.name);
        }
    }

    static Texture2D Extract(Texture2D input)
    {
        int n = input.width;
        var pixels = input.GetPixels32();
        var luma = new float[pixels.Length];
        for (int k = 0; k < pixels.Length; k++)
        {
            var p = pixels[k];
            if (p.a != 255) throw new ArgumentException("Use opaque input");
            luma[k] = (0.2126f*p.r + 0.7152f*p.g + 0.0722f*p.b) / 255f;
        }
        // Periodic separable box blur removes broad lighting and color.
        int r = n / 128;
        var temp = new float[luma.Length];
        var low = new float[luma.Length];
        void Blur(float[] src, float[] dst, int step, int stride)
        {
            for (int y = 0; y < n; y++)
            {
                int start = y * stride;
                double sum = 0;
                for (int x = -r; x <= r; x++) sum += src[start + (x+n)%n*step];
                for (int x = 0; x < n; x++)
                {
                    dst[start+x*step] = (float)(sum / (2*r+1));
                    sum += src[start+(x+r+1)%n*step] - src[start+(x-r+n)%n*step];
                }
            }
        }
        Blur(luma, temp, 1, n);
        Blur(temp, low, n, 1);
        for (int k = 0; k < pixels.Length; k++)
        {
            byte v = (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(0.5f + 2*(luma[k]-low[k])));
            pixels[k] = new Color32(v,v,v,255);
        }
        var map = new Texture2D(n,n,TextureFormat.RGBA32,true,true)
            { name = "Detail", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
        map.SetPixels32(pixels);
        map.Apply(true, false);
        return map;
    }
}
