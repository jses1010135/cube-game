using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CubeRhythm.Tests
{
    public class PixelArtTests
    {
        [Test]
        public void AT_A119_PixelArt_ImportsUnscaledAndUnfiltered()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/Pixel" });
            Assert.IsNotEmpty(guids);
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.AreEqual(TextureImporterType.Sprite, importer.textureType, path);
                Assert.AreEqual(0.5f, importer.spritePixelsPerUnit, path);
                Assert.AreEqual(FilterMode.Point, importer.filterMode, path);
                Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression, path);
                Assert.IsFalse(importer.mipmapEnabled, path);

                // 匯入時沒有被縮小：1 個 texel 仍是 2 個世界單位。
                importer.GetSourceTextureWidthAndHeight(out int width, out int height);
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                Assert.AreEqual(new Vector2(width * 2f, height * 2f), (Vector2)sprite.bounds.size, path);
            }
        }
    }
}
