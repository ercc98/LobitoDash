using System.Collections.Generic;
using System.Linq;
using ErccDev.Foundation.UI.Screens;
using ErccDev.Foundation.UI.UGUI;
using MagicVillageDash.Character.Interaction;
using MagicVillageDash.Localization;
using MagicVillageDash.UI;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MagicVillageDash.Tests
{
    public sealed class RunnerHudTests
    {
        private Scene _scene;

        [SetUp]
        public void SetUp() => _scene = EditorSceneManager.OpenPreviewScene("Assets/Scenes/RunnerScene.unity");

        [TearDown]
        public void TearDown() => EditorSceneManager.ClosePreviewScene(_scene);

        // SwipeInputConfig ignores touches that start over UI, so a raycast-enabled decoration eats swipes.
        [Test]
        public void Hud_OnlyInteractiveGraphicsCatchTouches()
        {
            var blocking = CatchingTouches("HUDCanvas")
                .Where(g => !g.GetComponentInParent<Selectable>(true))
                .Select(Name);

            CollectionAssert.IsEmpty(blocking);
        }

        [Test]
        public void Menus_LetTouchesThroughWhileClosed()
        {
            var loose = Menus.SelectMany(CatchingTouches).Where(g => !g.GetComponentInParent<UiScreen>(true)).Select(Name);
            CollectionAssert.IsEmpty(loose);

            var first = new SerializedObject(Canvas("MenusCanvas").GetComponent<ScreenNavigator>()).FindProperty("first").objectReferenceValue;
            Assert.IsNotNull(first);

            var open = _scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<UiScreen>(true))
                .Where(s => s != first && s.gameObject.activeSelf)
                .Select(s => s.name);
            CollectionAssert.IsEmpty(open);
        }

        // The pause button of the HUD stays under the open screens.
        [Test]
        public void EveryMenu_CoversTheHud()
        {
            var screens = Menus.SelectMany(name => Canvas(name).GetComponentsInChildren<UiScreen>(true)).ToArray();
            CollectionAssert.IsNotEmpty(screens);

            var open = screens
                .Where(s => !s.GetComponentsInChildren<Graphic>(true).Any(g => g.raycastTarget && g.transform.parent == s.transform && FillsItsParent(g.rectTransform)))
                .Select(s => s.name);

            CollectionAssert.IsEmpty(open);
        }

        // Pausing freezes the lens effect of an enemy: on a camera canvas it would bend the buttons away from their touches.
        [Test]
        public void ThePause_IsDrawnOverTheCameraEffects()
        {
            foreach (var screen in new UiScreen[] { One<PauseScreen>(), One<UiPopup>(), Canvas("SettingsCanvas").GetComponentInChildren<UiScreen>(true) })
                Assert.AreEqual(RenderMode.ScreenSpaceOverlay, screen.GetComponentInParent<Canvas>(true).renderMode, screen.name);
        }

        // Its camera draws over every screen: anywhere else it would stand in front of the buttons.
        [Test]
        public void TheFrontWolf_ShowsOnlyOnTheStart()
        {
            var panels = new SerializedObject(One<WolfTapReaction>()).FindProperty("requiredPanels");
            var names = Enumerable.Range(0, panels.arraySize)
                .Select(i => panels.GetArrayElementAtIndex(i).objectReferenceValue)
                .Select(p => p ? p.name : "missing");

            CollectionAssert.AreEqual(new[] { "StartScreen" }, names);
        }

        [TestCase("HUDCanvas")]
        [TestCase("ToastUICanvas")]
        public void Hud_UsesTheProjectTheme(string name)
        {
            var canvas = Canvas(name);
            Assert.IsNotNull(canvas.GetComponent<UiThemeProvider>(), "no theme provider");

            var plain = canvas.GetComponentsInChildren<TMP_Text>().Where(t => !t.GetComponent<ThemedText>()).Select(t => $"{t.transform.parent.name}/{t.name}");
            CollectionAssert.IsEmpty(plain);
        }

        // The largest numbers a player is likely to reach.
        [TestCase(typeof(CoinHUDText), 99999f)]
        [TestCase(typeof(DistanceHUDText), 12345f)]
        [TestCase(typeof(ScoreHUDText), 99999f)]
        public void HudNumbers_FitTheirChips(System.Type counter, float value)
        {
            var hud = (MonoBehaviour)Canvas("HUDCanvas").GetComponentInChildren(counter, true);
            hud.gameObject.SetActive(true);
            var fields = new SerializedObject(hud);
            var label = (TMP_Text)fields.FindProperty("label").objectReferenceValue;
            var format = fields.FindProperty("format").stringValue;

            if (counter == typeof(ScoreHUDText)) label.text = string.Format(format, (int)value);
            else label.SetText(format, value);
            label.ForceMeshUpdate(true);
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)hud.transform);

            Assert.IsTrue(label.enableAutoSizing, "the number cannot shrink");
            var shown = label.GetParsedText();
            label.enableAutoSizing = false;
            label.fontSize = label.fontSizeMin;

            Assert.LessOrEqual(label.GetPreferredValues(shown).x, label.rectTransform.rect.width, shown);
        }

        [Test]
        public void Toasts_NeverCatchTouches()
        {
            CollectionAssert.IsEmpty(CatchingTouches("ToastUICanvas").Select(Name));
        }

        // Its gold is lost over the pale track without the outline.
        [Test]
        public void TheRiskText_IsReadableOverTheWorld()
        {
            var text = One<RiskPopupUI>().GetComponentInChildren<TMP_Text>(true);
            Assert.AreEqual("LilitaOne-Regular SDF Outline", text.fontSharedMaterial.name);
        }

        // The canvas matches the width, so every portrait phone is as wide as the reference.
        [Test]
        public void TheRiskText_FitsTheScreenAtItsStrongestPunch()
        {
            var popup = One<RiskPopupUI>();
            var label = popup.GetComponentInChildren<TMP_Text>(true);
            float screen = Canvas("HUDCanvas").GetComponent<CanvasScaler>().referenceResolution.x;
            label.enableAutoSizing = false;
            label.fontSize = label.fontSizeMax;

            foreach (var table in LocalizationEditorSettings.GetStringTableCollection(ContentText.Table).StringTables)
            foreach (var act in new[] { "Close call!", "Juked!", "Crash!" })
            {
                var shown = $"{table.GetEntry(act).Value} x5";
                Assert.LessOrEqual(label.GetPreferredValues(shown).x * popup.Punch.PunchFor(5), screen, shown);
            }
        }

        // PauseServiceBehaviour plays the sound: a cue on the button would sound twice.
        [Test]
        public void ThePauseButton_PausesAndSoundsOnce()
        {
            var button = Canvas("HUDCanvas").GetComponentsInChildren<UiButton>(true).Single();

            Assert.AreEqual(UiCue.None, button.Cue);
            Assert.AreEqual(1, button.onClick.GetPersistentEventCount());
            Assert.IsInstanceOf<Pause.PauseServiceBehaviour>(button.onClick.GetPersistentTarget(0));
            Assert.AreEqual("Toggle", button.onClick.GetPersistentMethodName(0));
        }

        // ---------- Helpers ----------

        private static readonly string[] Menus = { "MenusCanvas", "PauseCanvas", "SettingsCanvas" };

        private T One<T>() where T : Component => _scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).Single();

        private Canvas Canvas(string name) => _scene.GetRootGameObjects()
            .SelectMany(r => r.GetComponentsInChildren<Canvas>(true))
            .Single(c => c.name == name);

        private IEnumerable<Graphic> CatchingTouches(string canvas)
            => Canvas(canvas).GetComponentsInChildren<Graphic>(true).Where(g => g.raycastTarget);

        private static bool FillsItsParent(RectTransform rect)
            => rect.anchorMin == Vector2.zero && rect.anchorMax == Vector2.one && rect.offsetMin.x <= 0f && rect.offsetMin.y <= 0f
            && rect.offsetMax.x >= 0f && rect.offsetMax.y >= 0f;

        private static string Name(Graphic g) => $"{g.transform.parent.name}/{g.name}";
    }
}
