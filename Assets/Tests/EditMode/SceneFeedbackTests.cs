using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;

namespace MagicVillageDash.Tests
{
    /// <summary>Reads the Feel feedbacks from the text of the scenes, so the tests need no reference to Feel.</summary>
    public sealed class SceneFeedbackTests
    {
        // They play outside AudioManager, so they ignore the volume of the settings.
        [Test]
        public void BuiltScenes_HaveNoFeelSounds()
        {
            var sounds = EditorBuildSettings.scenes.Where(s => s.enabled)
                .SelectMany(s => ActiveFeedbacks(s.path).Where(f => f.Contains("Sound")).Select(f => $"{s.path}: {f}"));

            CollectionAssert.IsEmpty(sounds);
        }

        // The Cinemachine Brain writes the pose and the lens after them, so nobody would see them.
        [TestCase("MMF_CameraShake")]
        [TestCase("MMF_CameraZoom")]
        public void RunnerScene_MovesTheCameraOnlyThroughCinemachine(string feedback)
            => CollectionAssert.DoesNotContain(ActiveFeedbacks("Assets/Scenes/RunnerScene.unity"), feedback);

        private static string[] ActiveFeedbacks(string scene)
            => Regex.Matches(File.ReadAllText(scene), @"type: \{class: (MMF_\w+),[^}]*\}\s+data:\s+Active: 1")
                .Select(m => m.Groups[1].Value).ToArray();
    }
}
