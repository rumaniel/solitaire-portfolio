using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace Tests.EditMode
{
    /// <summary>Pins the baked app icon and marks, and the PlayerSettings that point at them.</summary>
    [TestFixture]
    public class BrandSettingsTests
    {
        private const string App = "Assets/Sprites/App/";
        private const string Background = App + "appicon_background.png";
        private const string Foreground = App + "appicon_foreground.png";
        private const string Full = App + "appicon_full.png";
        private const string BrandMark = App + "brand_mark.png";
        private const string StudioLockup = App + "studio_lockup.png";
        private const string Round = App + "appicon_round.png";
        private const string StoreIcon = "Docs/play-store/icon-512.png";

        /// <summary>The board's default felt (Square64 tinted 32,78,74): the Login screen's first frame, before the theme paints it.</summary>
        public static readonly Color32 Felt = new(32, 78, 74, 255);

        /// <summary>Android draws the background layer as is; a transparent pixel there shows black or the wallpaper behind the icon.</summary>
        [Test]
        public void IconBackground_IsOpaqueEverywhere()
        {
            var pixels = Load(Background, out int width, out int height);
            for (int gy = 0; gy < 16; gy++)
            for (int gx = 0; gx < 16; gx++)
            {
                int x = (gx * (width - 1)) / 15;
                int y = (gy * (height - 1)) / 15;
                Assert.AreEqual(255, pixels[(y * width) + x].a, $"pixel {x},{y}");
            }
        }

        /// <summary>Launchers may cut anything outside the 66-unit circle of the 108-unit adaptive canvas.</summary>
        [Test]
        public void IconForeground_StaysInsideTheSafeCircle()
        {
            var pixels = Load(Foreground, out int width, out int height);
            Assert.AreEqual(1024, width);
            Assert.AreEqual(1024, height);

            float radius = (33f / 108f) * width;
            float centre = (width - 1) / 2f;
            int outside = 0;
            int drawn = 0;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                if (pixels[(y * width) + x].a == 0)
                    continue;
                drawn++;
                float dx = x - centre;
                float dy = y - centre;
                if (((dx * dx) + (dy * dy)) > (radius * radius))
                    outside++;
            }

            Assert.AreEqual(0, outside, "pixels of the mark outside the safe circle");
            // The centre itself falls in the spade cut-out, so the mark's presence is checked by its area (about 13% of the canvas).
            Assert.Greater(drawn, (width * height) / 10, "the foreground is (nearly) empty");
        }

        [Test]
        public void IconFull_IsOpaque()
        {
            var pixels = Load(Full, out int width, out int height);
            foreach (var (x, y) in new[] { (0, 0), (width - 1, 0), (0, height - 1), (width - 1, height - 1), (width / 2, height / 2) })
                Assert.AreEqual(255, pixels[(y * width) + x].a, $"pixel {x},{y}");
        }

        /// <summary>Launchers show the middle 72 of the adaptive icon's 108 units; the flat icons draw the same window, so the card is as big there as on the home screen.</summary>
        [TestCase(Full)]
        [TestCase(Round)]
        [TestCase(StoreIcon)]
        public void FlatIcons_DrawTheCardAtLauncherScale(string path)
        {
            var pixels = Load(path, out int width, out int height);
            float unit = width / 72f;
            int minX = width, maxX = -1, minY = height, maxY = -1;
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                var pixel = pixels[(y * width) + x];
                // Cream and gold are bright, the felt is dark: the card is the bright pixels' bounding box.
                if ((pixel.a < 200) || (pixel.r <= 150))
                    continue;
                minX = Mathf.Min(minX, x);
                maxX = Mathf.Max(maxX, x);
                minY = Mathf.Min(minY, y);
                maxY = Mathf.Max(maxY, y);
            }

            Assert.AreEqual(34f * unit, (maxX - minX) + 1, unit / 2f, "card width");
            Assert.AreEqual(50f * unit, (maxY - minY) + 1, unit / 2f, "card height");
        }

        /// <summary>Round launchers on Android 7.1 show the round icon as is, so everything outside the circle is transparent.</summary>
        [Test]
        public void IconRound_IsACircle()
        {
            var pixels = Load(Round, out int width, out int height);
            Color32 At(int x, int y) => pixels[(y * width) + x];

            Assert.AreEqual(0, At(0, 0).a, "corner");
            Assert.AreEqual(0, At(80, 80).a, "outside the circle");
            Assert.AreEqual(255, At(width / 2, 4).a, "inside the circle, at its edge");
            Assert.AreEqual(255, At(4, height / 2).a, "inside the circle, at its edge");
        }

        [TestCase(BrandMark, 600, 840)]
        [TestCase(StudioLockup, 1440, 1440)]
        public void Marks_HaveTheirSizes(string path, int expectedWidth, int expectedHeight)
        {
            var pixels = Load(path, out int width, out int height);
            Assert.AreEqual(expectedWidth, width);
            Assert.AreEqual(expectedHeight, height);
            Assert.AreEqual(0, pixels[0].a, "corner");
            Assert.AreEqual(0, pixels[(width * height) - 1].a, "corner");
        }

        /// <summary>The mangru.dev mark centred with "STUDIO MANGRU" under it, and nothing else on the square.</summary>
        [Test]
        public void StudioLockup_DrawsTheMarkAndTheName()
        {
            var pixels = Load(StudioLockup, out int width, out int height);
            // Texture rows run bottom-up; the coordinates below are measured from the top, like the bake page.
            Color32 At(int x, int y) => pixels[((height - 1 - y) * width) + x];

            var wall = At(561, 460);
            Assert.AreEqual(255, wall.a, "the top-left of the ㅁ wall");
            Assert.LessOrEqual(Mathf.Abs(wall.r - 0xF5), 2, "cream");
            Assert.LessOrEqual(Mathf.Abs(wall.g - 0xF0), 2, "cream");
            Assert.LessOrEqual(Mathf.Abs(wall.b - 0xE6), 2, "cream");

            const int nameTop = 1064;
            const int nameBottom = 1132;
            int name = 0;
            for (int y = nameTop; y <= nameBottom; y++)
            for (int x = 0; x < width; x++)
                if (At(x, y).a > 0)
                    name++;
            int nameBandArea = width * ((nameBottom - nameTop) + 1);
            Assert.Greater(name, nameBandArea / 100, "the name band is (nearly) empty");

            const int drawnTop = 400;
            const int drawnBottom = 1150;
            int stray = 0;
            for (int y = 0; y < height; y++)
            {
                if ((y >= drawnTop) && (y <= drawnBottom))
                    continue;
                for (int x = 0; x < width; x++)
                    if (At(x, y).a > 0)
                        stray++;
            }
            Assert.AreEqual(0, stray, "pixels drawn above the mark or below the name");
        }

        [Test]
        public void AndroidIcons_UseTheBakedFiles()
        {
            var background = AssetDatabase.LoadAssetAtPath<Texture2D>(Background);
            var foreground = AssetDatabase.LoadAssetAtPath<Texture2D>(Foreground);
            var full = AssetDatabase.LoadAssetAtPath<Texture2D>(Full);

            var adaptive = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, AndroidPlatformIconKind.Adaptive);
            Assert.IsNotEmpty(adaptive);
            foreach (var icon in adaptive)
                CollectionAssert.AreEqual(new[] { background, foreground }, icon.GetTextures(), $"adaptive {icon.width}");

            // Unity 6.3 marks the Round and Legacy kinds obsolete, so they are found by name; Android 7.1 (minSdk 25) still uses them.
            var kinds = PlayerSettings.GetSupportedIconKinds(NamedBuildTarget.Android);
            var round = AssetDatabase.LoadAssetAtPath<Texture2D>(Round);
            foreach (var icon in PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kinds.Single(kind => kind.ToString().StartsWith("Round"))))
                CollectionAssert.AreEqual(new[] { round }, icon.GetTextures(), $"round {icon.width}");
            foreach (var icon in PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, kinds.Single(kind => kind.ToString().StartsWith("Legacy"))))
                CollectionAssert.AreEqual(new[] { full }, icon.GetTextures(), $"legacy {icon.width}");

            // The default icon covers every other target (WebGL, Editor).
            Assert.AreEqual(full, PlayerSettings.GetIcons(NamedBuildTarget.Unknown, IconKind.Any).FirstOrDefault(), "default icon");
        }

        /// <summary>The launch opens on the studio: its lockup on its purple, no Unity logo screen.</summary>
        [Test]
        public void Splash_IsTheStudioLockupOnPurple()
        {
            Assert.IsFalse(PlayerSettings.SplashScreen.show, "the Unity splash screen is on");
            Assert.AreEqual(UiTokens.StudioPurple, (Color32)PlayerSettings.SplashScreen.backgroundColor);
            // ScaleToFit fits the square to the width of a portrait phone, as the boot screen's width-matched canvas does.
            Assert.AreEqual(AndroidSplashScreenScale.ScaleToFit, PlayerSettings.Android.splashScreenScale);

            var settings = new SerializedObject(Unsupported.GetSerializedAssetInterfaceSingleton("PlayerSettings"));
            foreach (var field in new[] { "androidSplashScreen", "m_VirtualRealitySplashScreen" })
            {
                var image = settings.FindProperty(field);
                Assert.IsNotNull(image, $"PlayerSettings has no {field}");
                Assert.AreEqual("studio_lockup", image.objectReferenceValue != null ? image.objectReferenceValue.name : "none", field);
            }
        }

        /// <summary>Decodes the file itself, so the texture's import settings (readable or not) do not matter.</summary>
        private static Color32[] Load(string path, out int width, out int height)
        {
            Assert.IsTrue(File.Exists(path), $"{path} is missing");
            var texture = new Texture2D(2, 2);
            try
            {
                Assert.IsTrue(texture.LoadImage(File.ReadAllBytes(path)), $"{path} is not a PNG");
                width = texture.width;
                height = texture.height;
                return texture.GetPixels32();
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }
    }
}
