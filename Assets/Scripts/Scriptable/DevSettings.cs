using UnityEngine;

/// <summary>
/// TESTING ke checks (Assets/_Game/Data/DevSettings.asset). Scene dobara banne par bhi yahi rehte hain.
/// Release build se pehle BAND karein - build ke waqt on hon to Unity khud warning deta hai.
/// </summary>
[CreateAssetMenu(fileName = "DevSettings", menuName = "Game/Dev Settings")]
public class DevSettings : ScriptableObject
{
    [Header("--- TESTING (release se pehle BAND karein) ---")]
    [Tooltip("Sab weapons foran istemal ho sakte hain (level aur khareed ki shart nahi)")]
    public bool unlockAllWeapons = false;
    [Tooltip("Coins kabhi kam nahi hote - upgrades / armor muft (testing)")]
    public bool unlimitedCoins = false;

    public static DevSettings Active { get; set; }
    public static bool UnlockAll => Active != null && Active.unlockAllWeapons;
    public static bool FreeCoins => Active != null && Active.unlimitedCoins;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Active = null;
}
