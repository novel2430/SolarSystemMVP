using UnityEngine;

/// <summary>
/// 「一組雙星系統」的資料封裝。
/// 不繼承 MonoBehaviour，只是 BinarySystemManager 用來記錄各種引用的容器。
/// </summary>
[System.Serializable]
public class BinarySystemInstance
{
    [Header("行星 ID")]
    public PlanetId planet1Id;
    public PlanetId planet2Id;

    [Header("Hierarchy 物件")]
    public GameObject root;                // 這一組雙星的根節點（盤面）
    public Transform rootTransform;        // = root.transform

    [Header("組件")]
    public BinaryLocalTime localTime;      // 這一組雙星的時間軸
    public BinaryOrbitController orbit;    // Kepler 軌道控制
    public TraceManager trace;             // 軌跡線

    [Header("行星 Transform")]
    public Transform planet1Transform;     // 實際代表 Planet1 的物件
    public Transform planet2Transform;     // 實際代表 Planet2 的物件

    /// <summary>
    /// 簡單判斷這個 Instance 是否有效。
    /// </summary>
    public bool IsValid =>
        root != null &&
        localTime != null &&
        orbit != null &&
        planet1Transform != null &&
        planet2Transform != null;
}
