using UnityEngine;

/// <summary>
/// 控制「一組雙星」的軌道與位置：
/// - 透過 BinaryLocalTime 取得這一組雙星的 Julian Date
/// - 用 OrbitElementLibrary + KeplerOrbitSolver 計算兩顆行星的日心座標（AU）
/// - 根據視角模式（Heliocentric / Planet1Centered / Planet2Centered）
///   再加上 worldOrigin 的平移與旋轉，決定兩顆星在場景中的世界座標。
///
/// 建議掛在「某一組雙星系統的 root GameObject」上，
/// 並由 BinarySystemManager 負責實例化行星 prefab、指定 planet1/2 Transform 與 BinaryLocalTime。
/// </summary>
public class BinaryOrbitController : MonoBehaviour
{

    #region Inspector fields

    [Header("時間來源（單一雙星的時間軸）")]
    [Tooltip("控制這一組雙星所使用的 Julian Date。若未指定，Awake 時會嘗試從同一個 GameObject 上抓。")]
    [SerializeField] private BinaryLocalTime localTime;

    [Header("這一組雙星的行星 ID")]
    [Tooltip("行星1的 PlanetId，例如 Earth。")]
    [SerializeField] private PlanetId planet1Id = PlanetId.Earth;

    [Tooltip("行星2的 PlanetId，例如 Venus。")]
    [SerializeField] private PlanetId planet2Id = PlanetId.Venus;

    [Header("對應到場景裡的行星物件")]
    [Tooltip("場景中代表 Planet1 的 GameObject Transform。")]
    [SerializeField] private Transform planet1Transform;

    [Tooltip("場景中代表 Planet2 的 GameObject Transform。")]
    [SerializeField] private Transform planet2Transform;

    [Header("視角設定")]
    [SerializeField] private OrbitViewMode viewMode = OrbitViewMode.Heliocentric;

    [Tooltip("將 AU 單位縮放為 Unity 世界單位。例如 10 代表 1 AU = 10 單位。")]
    [SerializeField] private float visualScale = 10f;

    [Tooltip("整個座標系的世界偏移／旋轉根節點。不指定則使用世界原點 + 無旋轉。")]
    [SerializeField] private Transform worldOrigin;

    #endregion

    #region Internal state

    // 緩存的軌道元素
    private OrbitElements elements1;
    private OrbitElements elements2;

    // 最近一次計算出的「日心座標」（單位：AU）
    private Vector3 planet1SunPos;
    private Vector3 planet2SunPos;

    #endregion

    #region Public properties

    /// <summary>
    /// 目前的視角模式。
    /// </summary>
    public OrbitViewMode CurrentViewMode => viewMode;

    public PlanetId Planet1Id => planet1Id;
    public PlanetId Planet2Id => planet2Id;

    /// <summary>
    /// 最近一次計算出的行星1日心座標（AU）。
    /// </summary>
    public Vector3 Planet1SunPosition => planet1SunPos;

    /// <summary>
    /// 最近一次計算出的行星2日心座標（AU）。
    /// </summary>
    public Vector3 Planet2SunPosition => planet2SunPos;

    /// <summary>
    /// 兩顆行星的日心座標距離（AU）。
    /// </summary>
    public float DistanceBetweenPlanetsAU =>
        Vector3.Distance(planet1SunPos, planet2SunPos);

    #endregion

    #region Mono lifecycle

    private void Awake()
    {
        if (localTime == null)
        {
            localTime = GetComponent<BinaryLocalTime>();
            if (localTime == null)
            {
                Debug.LogError("[BinaryOrbitController] 找不到 BinaryLocalTime，請在 Inspector 指定或與此腳本掛在同一物件上。");
            }
        }

        if (planet1Transform == null || planet2Transform == null)
        {
            Debug.LogWarning("[BinaryOrbitController] planet1Transform 或 planet2Transform 尚未指定，請在 Inspector 拉入對應行星物件。");
        }

        LoadOrbitElements();
    }

    private void OnValidate()
    {
        // 在 Inspector 改了 planet1Id / planet2Id 時，更新軌道元素
        LoadOrbitElements();
    }

    private void LateUpdate()
    {
        if (localTime == null || planet1Transform == null || planet2Transform == null)
            return;

        // 1) 取得目前這一組雙星的 Julian Date（由 BinaryLocalTime 控制）
        double jd = localTime.CurrentJulianDate;

        // 2) 用 Kepler 計算兩顆行星的日心座標（AU）
        planet1SunPos = KeplerOrbitSolver.CalculatePosition(elements1, jd);
        planet2SunPos = KeplerOrbitSolver.CalculatePosition(elements2, jd);

        // 3) 在「座標系空間」計算兩顆行星的位置（local 座標，尚未套用 worldOrigin）
        Vector3 p1Local;
        Vector3 p2Local;

        switch (viewMode)
        {
            case OrbitViewMode.Heliocentric:
                // 以太陽為中心：兩顆星都依照日心座標擺放
                p1Local = planet1SunPos * visualScale;
                p2Local = planet2SunPos * visualScale;
                break;

            case OrbitViewMode.Planet1Centered:
                // 以行星1為中心：planet1 固定在原點，planet2 為相對位移
                p1Local = Vector3.zero;
                p2Local = (planet2SunPos - planet1SunPos) * visualScale;
                break;

            case OrbitViewMode.Planet2Centered:
                // 以行星2為中心：planet2 固定在原點，planet1 為相對位移
                p2Local = Vector3.zero;
                p1Local = (planet1SunPos - planet2SunPos) * visualScale;
                break;

            default:
                p1Local = planet1SunPos * visualScale;
                p2Local = planet2SunPos * visualScale;
                break;
        }

        // 4) 套用「整個盤面的平移與旋轉」
        Vector3 originPos;
        Quaternion originRot;

        if (worldOrigin != null)
        {
            originPos = worldOrigin.position;
            originRot = worldOrigin.rotation;
        }
        else
        {
            originPos = Vector3.zero;
            originRot = Quaternion.identity;
        }

        Vector3 p1World = originPos + originRot * p1Local;
        Vector3 p2World = originPos + originRot * p2Local;

        // 5) 寫回行星 Transform 的世界座標
        planet1Transform.position = p1World;
        planet2Transform.position = p2World;
    }

    #endregion

    #region Private helpers

    /// <summary>
    /// 從 OrbitElementLibrary 根據 PlanetId 讀取軌道參數。
    /// </summary>
    private void LoadOrbitElements()
    {
        elements1 = OrbitElementLibrary.GetElements(planet1Id);
        elements2 = OrbitElementLibrary.GetElements(planet2Id);
    }

    #endregion

    #region Public API (給 Manager / UI 使用)

    /// <summary>
    /// 在執行中切換這一組雙星的行星配對。
    /// （行星 prefab / Transform 由外部管理，這裡只切換計算用的 PlanetId） 
    /// </summary>
    public void SetPlanetPair(PlanetId id1, PlanetId id2)
    {
        planet1Id = id1;
        planet2Id = id2;
        LoadOrbitElements();
    }

    /// <summary>
    /// 設定這一組雙星的視角模式。
    /// </summary>
    public void SetViewMode(OrbitViewMode mode)
    {
        viewMode = mode;
    }

    /// <summary>
    /// 用於 UI Slider 調整視覺縮放。
    /// </summary>
    public void SetVisualScale(float scale)
    {
        visualScale = Mathf.Max(0.0001f, scale);
    }

    /// <summary>
    /// 指定這一組雙星使用哪個 BinaryLocalTime（若你想動態換）。
    /// </summary>
    public void SetLocalTime(BinaryLocalTime time)
    {
        localTime = time;
    }

    /// <summary>
    /// 讓外部在執行中動態更換「盤面根節點」。
    /// </summary>
    public void SetWorldOrigin(Transform origin)
    {
        worldOrigin = origin;
    }

    /// <summary>
    /// 由外部程式指定這兩顆行星實際使用的 Transform（例如 Manager 動態建立 prefab 之後）。
    /// </summary>
    public void SetPlanetTransforms(Transform p1, Transform p2)
    {
        planet1Transform = p1;
        planet2Transform = p2;
    }

    public float GetVisualScale()
    {
        return visualScale;
    }

    public void EvaluateWorldPositionsAtJulianDate(double jd, out Vector3 p1World, out Vector3 p2World)
    {
        LoadOrbitElements();

        Vector3 p1Sun = KeplerOrbitSolver.CalculatePosition(elements1, jd);
        Vector3 p2Sun = KeplerOrbitSolver.CalculatePosition(elements2, jd);

        Vector3 p1Local;
        Vector3 p2Local;

        switch (viewMode)
        {
            case OrbitViewMode.Heliocentric:
                p1Local = p1Sun * visualScale;
                p2Local = p2Sun * visualScale;
                break;
            case OrbitViewMode.Planet1Centered:
                p1Local = Vector3.zero;
                p2Local = (p2Sun - p1Sun) * visualScale;
                break;
            case OrbitViewMode.Planet2Centered:
                p2Local = Vector3.zero;
                p1Local = (p1Sun - p2Sun) * visualScale;
                break;
            default:
                p1Local = p1Sun * visualScale;
                p2Local = p2Sun * visualScale;
                break;
        }

        Vector3 originPos;
        Quaternion originRot;

        if (worldOrigin != null)
        {
            originPos = worldOrigin.position;
            originRot = worldOrigin.rotation;
        }
        else
        {
            originPos = Vector3.zero;
            originRot = Quaternion.identity;
        }

        p1World = originPos + originRot * p1Local;
        p2World = originPos + originRot * p2Local;
    }

    #endregion
}
