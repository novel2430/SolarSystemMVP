using UnityEngine;

/// <summary>
/// 根據 SimulationTime 提供的時間，
/// 使用 Kepler 軌道元素計算兩顆行星在「日心座標系」下的位置。
/// 
/// 注意：
/// - 這裡輸出的座標單位是「AU」
/// - 原點在太陽中心
/// - 之後要切換地心/金星心視角，會在 ViewFrameController 裡做
/// </summary>
public class OrbitSimulationManager : MonoBehaviour
{
    [Header("時間來源")]
    [Tooltip("模擬時間控制器。如果沒指定，Awake 會自動在場景找一個。")]
    [SerializeField] private SimulationTime simulationTime;

    [Header("要模擬的兩顆行星")]
    [SerializeField] private PlanetId planet1 = PlanetId.Earth;
    [SerializeField] private PlanetId planet2 = PlanetId.Venus;

    [Header("偵錯顯示")]
    [Tooltip("在 Scene 檢視中畫出日心座標位置（乘一個 debugScale 以便看得見）。")]
    [SerializeField] private bool drawGizmos = false;

    [Tooltip("日心座標在 Scene 檢視中的偵錯縮放倍率（不影響實際計算）。")]
    [SerializeField] private float debugScale = 10f;

    // 內部使用的軌道元素
    private OrbitElements elements1;
    private OrbitElements elements2;

    // 計算出來的日心座標（單位：AU）
    private Vector3 planet1SunPos;
    private Vector3 planet2SunPos;

    /// <summary>
    /// 第一顆行星（日心座標，AU）。
    /// </summary>
    public Vector3 Planet1SunPosition => planet1SunPos;

    /// <summary>
    /// 第二顆行星（日心座標，AU）。
    /// </summary>
    public Vector3 Planet2SunPosition => planet2SunPos;

    /// <summary>
    /// 兩顆行星之間的距離（AU）。
    /// </summary>
    public float DistanceBetweenPlanetsAU
        => Vector3.Distance(planet1SunPos, planet2SunPos);

    /// <summary>
    /// 讀取目前設定的行星 ID。
    /// </summary>
    public PlanetId Planet1Id => planet1;
    public PlanetId Planet2Id => planet2;

    private void Awake()
    {
        // 沒手動指定 SimulationTime 就自動找一個
        if (simulationTime == null)
        {
            simulationTime = FindObjectOfType<SimulationTime>();
            if (simulationTime == null)
            {
                Debug.LogError("[OrbitSimulationManager] 找不到 SimulationTime，請在場景中放一個並指定。");
            }
        }

        // 根據選擇的行星，載入對應軌道元素
        LoadOrbitElements();
    }

    private void OnValidate()
    {
        // 在 Inspector 改了 planet1 / planet2 時，更新軌道元素
        LoadOrbitElements();
    }

    /// <summary>
    /// 從 OrbitElementLibrary 根據 PlanetId 讀取軌道參數。
    /// </summary>
    private void LoadOrbitElements()
    {
        elements1 = OrbitElementLibrary.GetElements(planet1);
        elements2 = OrbitElementLibrary.GetElements(planet2);
    }

    private void Update()
    {
        if (simulationTime == null)
            return;

        // 1) 取得目前的 Julian Date
        double jd = simulationTime.GetCurrentJulianDate();

        // 2) 使用 Kepler 計算兩顆行星的日心座標（AU）
        planet1SunPos = KeplerOrbitSolver.CalculatePosition(elements1, jd);
        planet2SunPos = KeplerOrbitSolver.CalculatePosition(elements2, jd);
    }

    private void OnDrawGizmos()
    {
        if (!drawGizmos)
            return;

        // 畫出太陽位置（原點）
        Gizmos.color = Color.yellow;
        Gizmos.DrawSphere(Vector3.zero, 0.2f * debugScale);

        // 畫出兩顆行星的日心座標位置（只做偵錯用：乘上 debugScale）
        Gizmos.color = Color.cyan;
        Gizmos.DrawSphere(planet1SunPos * debugScale, 0.1f * debugScale);

        Gizmos.color = Color.magenta;
        Gizmos.DrawSphere(planet2SunPos * debugScale, 0.1f * debugScale);

        // 畫出行星之間的連線
        Gizmos.color = Color.white;
        Gizmos.DrawLine(planet1SunPos * debugScale, planet2SunPos * debugScale);
    }
}
