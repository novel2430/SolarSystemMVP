using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 管理「多顆行星」的 Kepler 軌道計算，
/// 每幀根據 SimulationTime 計算所有指定行星的日心座標（AU）。
///
/// 功能定位：
/// - 取代「每個 OrbitSimulationManager 自己算一組」的做法，
///   改成一次算完多顆，減少重複計算與管理成本。
/// - 對外提供 GetSunPosition / GetDistance 等方法，
///   讓 ViewFrameController 或其他系統直接取用。
///
/// 注意：
/// - 這裡的所有座標都是「以太陽為原點的日心座標」，單位：AU。
/// - 不負責改任何行星 GameObject 的 Transform，
///   純粹是數據層，視覺轉換交給 ViewFrameController 之類的腳本處理。
/// </summary>
public class MultiPlanetOrbitManager : MonoBehaviour
{
    [Header("時間來源")]
    [Tooltip("模擬時間控制器。如果沒指定，Awake 會自動在場景找一個。")]
    [SerializeField] private SimulationTime simulationTime;

    [Header("需要參與計算的行星列表")]
    [Tooltip("在這裡列出你需要計算軌道的所有 PlanetId（例如 Earth, Venus, Mars 等）。")]
    [SerializeField] private PlanetId[] trackedPlanets =
    {
        PlanetId.Mercury,
        PlanetId.Venus,
        PlanetId.Earth,
        PlanetId.Mars,
        PlanetId.Jupiter,
        PlanetId.Saturn,
        PlanetId.Uranus,
        PlanetId.Neptune,
        PlanetId.Pluto
    };

    /// <summary>
    /// 目前已計算出的「日心座標（AU）」。
    /// key: PlanetId, value: Vector3(auX, auY, auZ)
    /// </summary>
    public IReadOnlyDictionary<PlanetId, Vector3> SunPositionsAU => sunPositions;

    // 內部：行星 → 軌道元素
    private readonly Dictionary<PlanetId, OrbitElements> elementsByPlanet =
        new Dictionary<PlanetId, OrbitElements>();

    // 內部：行星 → 最新一幀的日心座標（AU）
    private readonly Dictionary<PlanetId, Vector3> sunPositions =
        new Dictionary<PlanetId, Vector3>();

    // 簡單快取目前這一幀使用的 Julian Date
    private double currentJulianDate;

    private void Awake()
    {
        if (simulationTime == null)
        {
            simulationTime = FindObjectOfType<SimulationTime>();
            if (simulationTime == null)
            {
                Debug.LogError("[MultiPlanetOrbitManager] 找不到 SimulationTime，請在場景中放一個並指定。");
            }
        }

        InitializeOrbitElements();
    }

    private void OnValidate()
    {
        // 在 Inspector 改了 trackedPlanets 時，重新載入對應軌道元素
        if (Application.isPlaying) return;
        InitializeOrbitElements();
    }

    /// <summary>
    /// 依照 trackedPlanets 從 OrbitElementLibrary 讀取軌道元素。
    /// 只在 Awake / OnValidate 時呼叫，不在每幀呼叫。
    /// </summary>
    private void InitializeOrbitElements()
    {
        elementsByPlanet.Clear();

        if (trackedPlanets == null)
            return;

        foreach (var pid in trackedPlanets)
        {
            // 避免重複 key
            if (elementsByPlanet.ContainsKey(pid))
                continue;

            var elem = OrbitElementLibrary.GetElements(pid);
            elementsByPlanet[pid] = elem;
        }
    }

    private void Update()
    {
        if (simulationTime == null)
            return;

        // 1) 取得目前的 Julian Date（整個 manager 只算一次）
        currentJulianDate = simulationTime.GetCurrentJulianDate();

        // 2) 針對每顆被追蹤的行星，更新日心座標
        foreach (var kvp in elementsByPlanet)
        {
            PlanetId pid = kvp.Key;
            OrbitElements elem = kvp.Value;

            Vector3 posAu = KeplerOrbitSolver.CalculatePosition(elem, currentJulianDate);
            sunPositions[pid] = posAu;
        }
    }

    #region Public API

    /// <summary>
    /// 取得某顆行星「以太陽為原點」的日心座標（AU）。
    /// 若該行星未被 tracked，會拋出警告並回傳 Vector3.zero。
    /// </summary>
    public Vector3 GetSunPosition(PlanetId planetId)
    {
        if (sunPositions.TryGetValue(planetId, out var pos))
        {
            return pos;
        }

        Debug.LogWarning($"[MultiPlanetOrbitManager] 要求的 PlanetId={planetId} 不在 trackedPlanets 列表中，請在 Inspector 中加入。");
        return Vector3.zero;
    }

    /// <summary>
    /// 嘗試取得某顆行星日心座標（AU），回傳 bool 表示是否成功。
    /// </summary>
    public bool TryGetSunPosition(PlanetId planetId, out Vector3 positionAu)
    {
        return sunPositions.TryGetValue(planetId, out positionAu);
    }

    /// <summary>
    /// 取得兩顆行星之間的距離（單位：AU）。
    /// 若任一行星未被追蹤，會回傳 0 並輸出警告。
    /// </summary>
    public float GetDistanceAU(PlanetId planetA, PlanetId planetB)
    {
        if (!sunPositions.TryGetValue(planetA, out var aPos))
        {
            Debug.LogWarning($"[MultiPlanetOrbitManager] PlanetId={planetA} 未被追蹤，無法計算距離。");
            return 0f;
        }

        if (!sunPositions.TryGetValue(planetB, out var bPos))
        {
            Debug.LogWarning($"[MultiPlanetOrbitManager] PlanetId={planetB} 未被追蹤，無法計算距離。");
            return 0f;
        }

        return Vector3.Distance(aPos, bPos);
    }

    /// <summary>
    /// 讓外部可以在執行中動態指定要追蹤的行星（會覆蓋原本列表）。
    /// 呼叫後會重建 elementsByPlanet，下幀開始計算。
    /// </summary>
    public void SetTrackedPlanets(PlanetId[] planetIds)
    {
        trackedPlanets = planetIds;
        InitializeOrbitElements();
    }

    /// <summary>
    /// 取得目前 Manager 使用的 Julian Date（給其它系統參考用）。
    /// </summary>
    public double GetCurrentJulianDate()
    {
        return currentJulianDate;
    }

    #endregion
}
