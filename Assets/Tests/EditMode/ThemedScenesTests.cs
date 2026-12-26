using System.Collections.Generic;
using System.Linq;
using ErccDev.Foundation.UI.UGUI;
using MagicVillageDash.Den.Placement;
using MagicVillageDash.UI;
using MagicVillageDash.UI.Gallery;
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
    public sealed class ThemedScenesTests
    {
        private const string CardPrefab = "Assets/Prefabs/UI/GalleryItemCard.prefab";

        private static readonly string[] OldFonts = { "CherryBombOne", "Fredoka", "Knewave" };

        private readonly List<Scene> _opened = new();
        private GameObject _card;

        [TearDown]
        public void TearDown()
        {
            foreach (var scene in _opened) EditorSceneManager.ClosePreviewScene(scene);
            _opened.Clear();
            if (_card) PrefabUtility.UnloadPrefabContents(_card);
        }

        [TestCase("MainMenuScene")]
        [TestCase("RunnerScene")]
        [TestCase("DenScene")]
        [TestCase("CollectionScene")]
        public void EveryCanvas_UsesTheProjectTheme(string name)
        {
            var canvases = All<Canvas>(Open(name))
                .Where(c => !c.transform.parent || !c.transform.parent.GetComponentInParent<Canvas>(true))
                .Where(c => c.name != "TutorialCanvas" && c.GetComponentsInChildren<TMP_Text>().Length > 0)
                .ToList();

            CollectionAssert.IsNotEmpty(canvases);
            foreach (var canvas in canvases)
            {
                var provider = canvas.GetComponent<UiThemeProvider>();
                Assert.IsNotNull(provider, canvas.name);
                Assert.IsNull(new SerializedObject(provider).FindProperty("theme").objectReferenceValue, canvas.name);
            }
        }

        [TestCase("IntroScene")]
        [TestCase("MainMenuScene")]
        [TestCase("RunnerScene")]
        [TestCase("DenScene")]
        [TestCase("CollectionScene")]
        public void EveryText_UsesAThemeFont(string name)
        {
            var theme = Resources.Load<UiTheme>("UiTheme");
            // A themed text takes its font when it wakes up, whatever the kit prefab saved.
            bool Themed(TMP_Text t) => t.GetComponent<ThemedText>() || t.font == theme.displayFont || t.font == theme.bodyFont;
            bool Old(TMP_Text t) => t.font && OldFonts.Any(t.font.name.StartsWith);

            var old = All<TMP_Text>(Open(name))
                .Where(t => Old(t) || !Themed(t))
                .Select(t => $"{t.transform.parent?.name}/{t.name}: {(t.font ? t.font.name : "no font")}");

            CollectionAssert.IsEmpty(old);
        }

        [Test]
        public void GalleryCard_ShowsEachState()
        {
            _card = PrefabUtility.LoadPrefabContents(CardPrefab);
            var view = _card.GetComponent<GalleryItemView>();
            var parts = new SerializedObject(view);
            T Part<T>(string field) where T : Object => (T)parts.FindProperty(field).objectReferenceValue;

            var frame = Part<GameObject>("earnedFrame");
            var overlay = Part<GameObject>("lockedOverlay");
            var title = Part<TMP_Text>("titleText");
            var fill = Part<Image>("progressFill");
            var percent = Part<TMP_Text>("progressText");
            Assert.IsTrue(frame, "no earned frame");

            view.Bind(null, "Cave", "A home", owned: true);
            Assert.IsTrue(frame.activeSelf);
            Assert.IsFalse(overlay.activeSelf);
            Assert.AreEqual("Cave", title.text);

            view.Bind(null, "Cave", "A home", owned: false);
            Assert.IsFalse(frame.activeSelf);
            Assert.IsTrue(overlay.activeSelf);
            Assert.IsFalse(fill.transform.parent.gameObject.activeSelf);

            view.Bind(null, "Cave", "A home", owned: false, hidden: true);
            Assert.AreEqual("???", title.text);

            view.Bind(null, "Cave", "A home", owned: false, progress01: 0.5f);
            Assert.IsTrue(fill.transform.parent.gameObject.activeSelf);
            Assert.AreEqual(0.5f, fill.fillAmount);
            Assert.AreEqual(Image.Type.Filled, fill.type);
            Assert.AreEqual("50%", percent.text);
        }

        [Test]
        public void GalleryCard_UsesTheThemeFonts()
        {
            _card = PrefabUtility.LoadPrefabContents(CardPrefab);

            var plain = _card.GetComponentsInChildren<TMP_Text>(true).Where(t => !t.GetComponent<ThemedText>()).Select(t => t.name);

            CollectionAssert.IsEmpty(plain);
        }

        // DenSceneNav and GallerySceneNav play their own sound: a cue on the button would sound twice.
        [TestCase("DenScene", typeof(DenSceneNav), "Home")]
        [TestCase("DenScene", typeof(DenSceneNav), "Colleciton")]
        [TestCase("CollectionScene", typeof(GallerySceneNav), "Back")]
        public void NavigationButtons_GoWhereTheyDidAndSoundOnce(string scene, System.Type target, string method)
        {
            var button = All<Button>(Open(scene)).Single(b => Enumerable.Range(0, b.onClick.GetPersistentEventCount())
                .Any(i => b.onClick.GetPersistentTarget(i) && b.onClick.GetPersistentTarget(i).GetType() == target
                          && b.onClick.GetPersistentMethodName(i) == method));

            Assert.IsInstanceOf<UiButton>(button);
            Assert.AreEqual(UiCue.None, ((UiButton)button).Cue);
        }

        // The tray has to catch the touch, or a drag over it pans the camera.
        [Test]
        public void DenTray_CatchesTouchesAndSaysWhenItIsEmpty()
        {
            var scene = Open("DenScene");
            var scroll = All<ScrollRect>(scene).Single();
            Assert.IsTrue(scroll.GetComponent<Graphic>().raycastTarget);

            var hint = new SerializedObject(All<DenTrayEmptyHint>(scene).Single());
            Assert.AreSame(scroll.content, hint.FindProperty("cells").objectReferenceValue);
            Assert.IsNotNull(hint.FindProperty("hint").objectReferenceValue);
        }

        [TestCase("Back")]
        [TestCase("Earned {0} / {1}")]
        [TestCase("Keep playing to discover this one.")]
        [TestCase("Reward Earned")]
        [TestCase("Nothing to place yet.")]
        public void Text_IsInTheStringTable(string key)
        {
            var table = LocalizationEditorSettings.GetStringTableCollection("LocalizationTable1");

            Assert.IsTrue(table.SharedData.Contains(key), key);
        }

        private Scene Open(string name)
        {
            var scene = EditorSceneManager.OpenPreviewScene($"Assets/Scenes/{name}.unity");
            _opened.Add(scene);
            return scene;
        }

        private static IEnumerable<T> All<T>(Scene scene) where T : Component
            => scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true));
    }
}
