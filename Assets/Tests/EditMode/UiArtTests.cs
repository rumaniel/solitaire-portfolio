using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Pins the sprites the sheet kit is built from: 9-slice shapes and Material Symbols icons.</summary>
    [TestFixture]
    public class UiArtTests
    {
        private const string ShapeFolder = "Assets/Sprites/UI/";
        private const string IconFolder = "Assets/Sprites/Icons/UI/";
        private const float IconSize = 192f;

        [TestCase("ui_fill_r72", 76f)]
        [TestCase("ui_line_r72", 76f)]
        [TestCase("ui_line_r56", 60f)]
        [TestCase("ui_line_r44", 48f)]
        [TestCase("ui_line_r36", 40f)]
        [TestCase("ui_shadow_r72", 132f)]
        public void Shape_IsSlicedSprite(string name, float border)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ShapeFolder}{name}.png");
            Assert.IsNotNull(sprite, $"Sprite not found: {name}");

            Assert.AreEqual(new Vector4(border, border, border, border), sprite.border);
            Assert.IsFalse(sprite.texture.isReadable, $"{name} should not be readable");
            Assert.AreEqual(1, sprite.texture.mipmapCount, $"{name} should have no mipmaps");
        }

        [TestCase("ui_switch_on")]
        [TestCase("ui_switch_off")]
        public void Switch_IsDoubleDensitySprite(string name)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{ShapeFolder}{name}.png");
            Assert.IsNotNull(sprite, $"Sprite not found: {name}");

            Assert.AreEqual(new Vector2(216f, 128f), sprite.rect.size);
            Assert.AreEqual(200f, sprite.pixelsPerUnit);
        }

        [TestCase("play_arrow")]
        [TestCase("restart_alt")]
        [TestCase("add_circle")]
        [TestCase("pin")]
        [TestCase("home")]
        [TestCase("close")]
        [TestCase("content_copy")]
        [TestCase("share")]
        [TestCase("fast_forward")]
        [TestCase("check_circle")]
        [TestCase("check")]
        [TestCase("lock")]
        [TestCase("local_fire_department")]
        [TestCase("chevron_right")]
        [TestCase("expand_more")]
        [TestCase("emoji_events")]
        [TestCase("playing_cards")]
        public void Icon_Exists(string glyph)
        {
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{IconFolder}ui_{glyph}.png");
            Assert.IsNotNull(sprite, $"Icon not found: ui_{glyph}");

            Assert.AreEqual(IconSize, sprite.rect.width);
            Assert.AreEqual(IconSize, sprite.rect.height);
        }
    }
}
