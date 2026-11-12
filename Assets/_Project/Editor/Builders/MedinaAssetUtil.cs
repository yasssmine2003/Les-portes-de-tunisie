using System.IO;
using UnityEditor;
using UnityEngine;

namespace PortesDeTunisie.EditorTools
{
    public static class MedinaAssetUtil
    {
        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)!.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        public enum TexKind { Albedo, Normal, Linear, AlbedoAlpha }

        /// <summary>Writes pixels to a PNG asset and configures its importer.</summary>
        public static Texture2D SaveTexture(string folder, string name, int w, int h, Color[] pixels, TexKind kind, bool clamp = false)
        {
            EnsureFolder(folder);
            string path = $"{folder}/{name}.png";
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false, kind != TexKind.Albedo && kind != TexKind.AlbedoAlpha);
            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(Path.GetFullPath(path), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.textureType = kind == TexKind.Normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            imp.sRGBTexture = kind == TexKind.Albedo || kind == TexKind.AlbedoAlpha;
            imp.alphaSource = kind == TexKind.AlbedoAlpha || kind == TexKind.Linear ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            imp.alphaIsTransparency = kind == TexKind.AlbedoAlpha;
            imp.wrapMode = clamp ? TextureWrapMode.Clamp : TextureWrapMode.Repeat;
            imp.mipmapEnabled = true;
            imp.anisoLevel = 8;
            imp.filterMode = FilterMode.Trilinear;
            imp.maxTextureSize = Mathf.Max(w, h);
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static Texture2D Load(string folder, string name) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{name}.png");
    }
}
