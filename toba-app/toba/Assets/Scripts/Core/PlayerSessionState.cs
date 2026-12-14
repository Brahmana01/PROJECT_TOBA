using UnityEngine;

public static class PlayerSessionState
{
    public static void ClearLocal()
    {
        foreach (string key in new string[] {
            "UserToken", "SavedUsername", "PlayerID", "PlayerLevel", "SelectedCharacterID",
            "Temp_CharID", "RegisterName", "BattleIsBot", "BattleBotName", "BattleBotLevel"
        }) PlayerPrefs.DeleteKey(key);
        PlayerPrefs.Save();
    }
}
