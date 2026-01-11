using UnityEngine;

/// <summary>
/// 簡單測試 KeplerOrbitSolver 是否正常運作的腳本。
/// 掛在一個 GameObject 上（例如一顆 Sphere），
/// 按 Play 之後就會看到它繞著世界原點（0,0,0）運行。
/// </summary>
public class TestKepler : MonoBehaviour
{
    [Header("行星設定")]
    [SerializeField] private PlanetId planet = PlanetId.Earth;

    [Tooltip("要被移動的目標。如果留空，就使用當前物件的 transform。")]
    [SerializeField] private Transform targetTransform;

    [Header("時間與軌道")]
    [Tooltip("模擬中「一天」在真實時間中要花幾秒。數值越大，跑得越快。")]
    [SerializeField] private double daysPerSecond = 10.0;

    [Tooltip("把 AU 單位轉成 Unity 世界單位的縮放倍率。")]
    [SerializeField] private float visualScale = 10f;

    // 從 epoch（例如 J2000）開始累積經過多少天
    private double simulationDays = 0.0;

    private OrbitElements elements;

    private void Awake()
    {
        if (targetTransform == null)
        {
            targetTransform = this.transform;
        }

        // 從靜態表中拿對應行星的軌道參數
        elements = OrbitElementLibrary.GetElements(planet);
    }

    private void Update()
    {
        // 1) 更新模擬時間（以「天」為單位）
        simulationDays += Time.deltaTime * daysPerSecond;

        // 2) 用 Kepler 計算這顆星在日心座標系下的位置（單位：AU）
        Vector3 posAu = KeplerOrbitSolver.CalculatePositionFromDaysSinceEpoch(
            elements,
            simulationDays
        );

        // 3) 轉成 Unity 世界座標（簡單地把 1 AU 映射成 visualScale 單位）
        Vector3 worldPos = posAu * visualScale;

        // 4) 寫回 transform
        targetTransform.position = worldPos;
    }

    private void OnDrawGizmos()
    {
        // 在原點畫一個小黃球當「太陽」參考用，方便你看軌道。
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(Vector3.zero, 0.2f);
    }
}
