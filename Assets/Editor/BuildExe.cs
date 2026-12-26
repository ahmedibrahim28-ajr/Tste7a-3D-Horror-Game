using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// One click: builds the game as a Windows .exe into  <project folder>/Builds/Tste7a/
// Send the WHOLE folder (zip it): the .exe needs the files next to it to run.
public static class BuildExe
{
    [MenuItem("Tste7a/Build Windows EXE")]
    public static void BuildWindows()
    {
        const string scenePath = "Assets/Scenes/Tste7a.unity";
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(scenePath) == null)
        {
            // the scene is made by Tste7a > Build Game; make it first if it is missing
            HouseBuilder.Build();
        }
        PlayerSettings.productName = GameManager.GameTitle;
        PlayerSettings.bundleVersion = GameManager.Version;

        string folder = "Builds/" + GameManager.GameTitle;
        BuildPlayerOptions o = new BuildPlayerOptions
        {
            scenes = new[] { scenePath },
            locationPathName = folder + "/" + GameManager.GameTitle + ".exe",
            target = BuildTarget.StandaloneWindows64,
            options = BuildOptions.None
        };
        BuildReport report = BuildPipeline.BuildPlayer(o);
        if (report.summary.result == BuildResult.Succeeded)
        {
            Debug.Log(GameManager.GameTitle + " built: " + System.IO.Path.GetFullPath(folder) + "  (zip this whole folder to submit it)");
            EditorUtility.RevealInFinder(o.locationPathName);
        }
        else
            Debug.LogError("Build failed (" + report.summary.result + "). Check the Console above for the first red error. " +
                           "If it says Windows build support is missing, add it in Unity Hub > Installs > your version > Add modules.");
    }
}
