#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Build se pehle: DevSettings ke testing checks (sab weapons / muft coins) on hon to poochho -
/// galti se store par muft game na chala jaye.
/// </summary>
public class DevSettingsBuildCheck : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        foreach (var guid in AssetDatabase.FindAssets("t:DevSettings"))
        {
            var s = AssetDatabase.LoadAssetAtPath<DevSettings>(AssetDatabase.GUIDToAssetPath(guid));
            if (s == null || (!s.unlockAllWeapons && !s.unlimitedCoins)) continue;
            string msg = $"TESTING checks ON hain:\n  Unlock All Weapons = {s.unlockAllWeapons}\n  Unlimited Coins = {s.unlimitedCoins}\n\nStore (release) build ke liye inhe BAND karein.";
            Debug.LogWarning("[DevSettings] " + msg);
            if (!Application.isBatchMode && !EditorUtility.DisplayDialog("Testing settings ON", msg, "Phir bhi build karo (testing)", "Ruko (band karta hoon)"))
                throw new BuildFailedException("Build roka gaya: DevSettings testing checks on hain.");
        }
    }
}
#endif
