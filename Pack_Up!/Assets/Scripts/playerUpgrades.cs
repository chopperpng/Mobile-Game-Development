using UnityEngine;

public class playerUpgrades : MonoBehaviour
{
    [Header("station upgrade levels")]

    [Range(1, 4)]
    public int boxStationLevel = 1;

    [Range(1, 4)]
    public int protectionStationLevel = 1;

    [Range(1, 4)]
    public int tapeStationLevel = 1;

    [Range(1, 4)]
    public int postageStationLevel = 1;
}
