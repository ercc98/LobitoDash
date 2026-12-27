using System.IO;
using UnityEditor.Android;
using UnityEngine;

namespace MagicVillageDash.EditorTools
{
    /// <summary>
    /// Lets Gradle build from a project folder with spaces in its path. The Google dependency resolver writes that path
    /// unescaped in settings.gradle, and rewrites the template on every build, so the generated file is fixed instead.
    /// </summary>
    public sealed class GradleRepoPathFixer : IPostGenerateGradleAndroidProject
    {
        const string Raw = ".replace(\"\\\\\", \"/\")";
        const string Escaped = Raw + ".replace(\" \", \"%20\")";

        public int callbackOrder => 100;

        public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
        {
            string file = Path.Combine(unityLibraryPath, "..", "settings.gradle");
            if (!File.Exists(file)) return;

            string text = File.ReadAllText(file);
            if (!text.Contains(Raw) || text.Contains(Escaped)) return;

            File.WriteAllText(file, text.Replace(Raw, Escaped));
            Debug.Log("[GradleRepoPathFixer] Escaped the spaces of the local repository path.");
        }
    }
}
