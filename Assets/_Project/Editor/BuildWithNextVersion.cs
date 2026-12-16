using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public class BuildWithNextVersion : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    public int callbackOrder => 0;

    private static string pendingBundleVersion;
    private static int pendingAndroidVersionCode;
    private static string pendingIosBuildNumber;
    private static bool hasPendingVersion;

    [MenuItem("Tools/Build/Android AAB (Next Version Name)")]
    public static void BuildAndroidAabWithNextVersion()
    {
        string folder = EditorUtility.SaveFolderPanel("빌드 출력 폴더 선택", "Builds", "");
        if (string.IsNullOrEmpty(folder)) return;

        // 실제 PlayerSettings는 아직 바꾸지 않고 '올라갈 버전'만 미리 계산
        string nextVersion = IncrementPatchVersion(PlayerSettings.bundleVersion);
        int nextVersionCode = PlayerSettings.Android.bundleVersionCode + 1;

        string ext = EditorUserBuildSettings.buildAppBundle ? "aab" : "apk";
        string fileName = $"peachpuzzle_{nextVersion}_vc{nextVersionCode}.{ext}";
        string outputPath = Path.Combine(folder, fileName);

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettingsScene.GetActiveSceneList(EditorBuildSettings.scenes),
            locationPathName = outputPath,
            target = BuildTarget.Android,
            options = EditorUserBuildSettings.development ? BuildOptions.Development : BuildOptions.None
        };

        BuildReport report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result == BuildResult.Succeeded)
        {
            Debug.Log($"[Build] 성공 및 버전 반영 완료: {outputPath}");
            EditorUtility.RevealInFinder(outputPath);
        }
        else
        {
            Debug.LogWarning($"[Build] 실패/취소({report.summary.result}) -> 기존 버전 유지: {PlayerSettings.bundleVersion} (vc{PlayerSettings.Android.bundleVersionCode})");
        }
    }

    public void OnPreprocessBuild(BuildReport report)
    {
        hasPendingVersion = false;

        pendingBundleVersion = IncrementPatchVersion(PlayerSettings.bundleVersion);
        pendingAndroidVersionCode = PlayerSettings.Android.bundleVersionCode;
        pendingIosBuildNumber = PlayerSettings.iOS.buildNumber;

        if (report.summary.platform == BuildTarget.Android)
        {
            pendingAndroidVersionCode += 1;
        }
        else if (report.summary.platform == BuildTarget.iOS)
        {
            if (int.TryParse(PlayerSettings.iOS.buildNumber, out int buildNum))
            {
                pendingIosBuildNumber = (buildNum + 1).ToString();
            }
        }

        hasPendingVersion = true;
    }

    public void OnPostprocessBuild(BuildReport report)
    {
        if (!hasPendingVersion) return;

        if (report.summary.result == BuildResult.Succeeded)
        {
            PlayerSettings.bundleVersion = pendingBundleVersion;

            if (report.summary.platform == BuildTarget.Android)
            {
                PlayerSettings.Android.bundleVersionCode = pendingAndroidVersionCode;
            }
            else if (report.summary.platform == BuildTarget.iOS)
            {
                PlayerSettings.iOS.buildNumber = pendingIosBuildNumber;
            }

            Debug.Log(
                $"[Version] 빌드 성공으로 버전 업데이트 -> Version: {PlayerSettings.bundleVersion}, " +
                $"Android Code: {PlayerSettings.Android.bundleVersionCode}, " +
                $"iOS Build: {PlayerSettings.iOS.buildNumber}"
            );
        }
        else
        {
            Debug.LogWarning(
                $"[Version] 빌드 실패/취소({report.summary.result}) -> 기존 버전 유지: " +
                $"{PlayerSettings.bundleVersion} (Android Code: {PlayerSettings.Android.bundleVersionCode})"
            );
        }

        hasPendingVersion = false;
    }

    private static string IncrementPatchVersion(string currentVersion)
    {
        if (string.IsNullOrWhiteSpace(currentVersion)) return "1.0.1";

        string[] parts = currentVersion.Split('.');
        if (parts.Length >= 3 && int.TryParse(parts[2], out int patch))
        {
            patch++;
            return $"{parts[0]}.{parts[1]}.{patch}";
        }

        return currentVersion;
    }
}