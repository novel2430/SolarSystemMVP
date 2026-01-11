using UnityEngine;
using UnityEngine.UI; // 引用 UI 類別來控制按鈕

public class TestSystemManager : MonoBehaviour
{
    [Header("System Manager")]
    public BinarySystemManager systemManager;

    [Header("UI 控制")]
    public Button createButton; // 用來創建雙星的按鈕

    [Header("Two Planets")]
    public PlanetId planet1Id;
    public PlanetId planet2Id;

    private void Start()
    {
        // 確保 SystemManager 和 UI 按鈕已經設置
        if (systemManager == null)
        {
            Debug.LogWarning("Auto Find Binary System Manager");
            systemManager = FindFirstObjectByType<BinarySystemManager>(); // 尋找場景中的 BinarySystemManager
        }

        if (createButton != null)
        {
            createButton.onClick.AddListener(OnCreateButtonClicked);
        }
        else
        {
            Debug.LogWarning("Create Button 沒有設定！");
        }
    }

    // 按鈕點擊事件
    private void OnCreateButtonClicked()
    {
        // 測試創建雙星，這裡我們隨便指定兩顆行星
        PlanetId planet1Id = this.planet1Id;  // 第一顆行星：地球
        PlanetId planet2Id = this.planet2Id;  // 第二顆行星：金星
        Vector3 centerPos = new Vector3(0, 0, 0); // 將它們創建在原點

        // 調用 CreateBinarySystem 方法創建新的雙星系統
        if(systemManager != null) 
          systemManager.CreateBinarySystem(planet1Id, planet2Id, centerPos);
    }
}
