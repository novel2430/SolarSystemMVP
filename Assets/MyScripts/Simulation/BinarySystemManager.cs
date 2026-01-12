using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 管理場景中「所有雙星系統」的總管：
/// - 提供新增 / 刪除雙星系統的 API
/// - 記錄每一組 BinarySystemInstance
/// - 管理當前選中的雙星系統，並提供控制時間/視角的介面
/// 
/// 使用前提：
/// - 場景內已有 OrbitElementLibrary / KeplerOrbitSolver 等靜態工具可用
/// - PlanetId enum 與對應的 prefab 已在 Inspector 設定
/// - TraceManager / BinaryLocalTime / BinaryOrbitController 已按我們前面版本實作
/// </summary>
public class BinarySystemManager : MonoBehaviour
{
    #region Planet prefab mapping

    [System.Serializable]
    private struct PlanetPrefabEntry
    {
        public PlanetId id;
        public GameObject prefab;
    }

    [Header("行星 Prefab 映射")]
    [Tooltip("PlanetId 對應的行星 prefab 列表。")]
    [SerializeField] private PlanetPrefabEntry[] planetPrefabs;

    [Tooltip("如果在 planetPrefabs 找不到對應的 PlanetId，就會使用這個 fallback prefab。")]
    [SerializeField] private GameObject fallbackPlanetPrefab;

    #endregion

    #region Trace / 系統預設設定

    [Header("雙星系統預設設定")]
    [Tooltip("預設使用的視角模式（例如預設以 Planet1 為中心）。")]
    [SerializeField]
    private OrbitViewMode defaultViewMode = OrbitViewMode.Heliocentric;

    [Tooltip("預設視覺縮放：1 AU 對應多少 Unity 單位。")]
    [SerializeField] private float defaultVisualScale = 10f;

    [Tooltip("預設本地時間 DaysPerSecond。例：10 = 每秒推進 10 天。")]
    [SerializeField] private float defaultDaysPerSecond = 10f;

    [Header("Trace 線設定")]
    [Tooltip("TraceManager 所使用的材質（建議是發光/Unlit 線材質）。")]
    [SerializeField] private Material traceLineMaterial;
    [SerializeField] private float powGamma = 30f;
    [SerializeField] private Color traceLineVertexColor;
    [SerializeField] private Color selectTraceLineVertexColor;

    [Tooltip("TraceManager 用來決定線寬方向的相機。不指定則自動使用 Camera.main。")]
    [SerializeField] private Camera targetCamera;

    [Tooltip("如果想把所有雙星系統整理成一個空 GameObject 底下，可以指定這個 transform。留空則使用 BinarySystemManager 自己的 transform。")]
    [SerializeField] private Transform systemsParent;


    #endregion

    public UIController uIController;

    #region Internal state

    private readonly List<BinarySystemInstance> systems = new List<BinarySystemInstance>();
    private Dictionary<GameObject, int> rootToIndex = new Dictionary<GameObject, int>();

    [SerializeField, Tooltip("目前選中的雙星系統 index（-1 代表沒有選中）。")]
    private int currentIndex = -1;

    #endregion

    #region Public properties

    /// <summary>
    /// 目前有多少組雙星系統。
    /// </summary>
    public int SystemCount => systems.Count;

    /// <summary>
    /// 目前選中的系統 index，-1 代表沒有。
    /// </summary>
    public int CurrentIndex => currentIndex;

    /// <summary>
    /// 是否有「當前選中的系統」。
    /// </summary>
    public bool HasCurrent => currentIndex >= 0 && currentIndex < systems.Count;

    /// <summary>
    /// 取得當前選中的系統（如果有的話）。
    /// </summary>
    public BinarySystemInstance CurrentSystem =>
        (HasCurrent ? systems[currentIndex] : null);

    #endregion

    #region Unity lifecycle

    private void Awake()
    {
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
            if (targetCamera == null)
            {
                Debug.LogWarning("[BinarySystemManager] 場景中找不到 Camera.main，TraceManager 會缺少 targetCamera。請在 Inspector 指定。");
            }
        }

        if (systemsParent == null)
        {
            systemsParent = this.transform;
        }
    }

    #endregion

    #region Public API - 建立 / 刪除 系統

    /// <summary>
    /// 建立一組新的雙星系統，並回傳對應的 BinarySystemInstance。
    /// 
    /// 你可以從 UI 或其他腳本呼叫這個函數。
    /// </summary>
    /// <param name="planet1Id">第一顆行星的 PlanetId（例如 Earth）。</param>
    /// <param name="planet2Id">第二顆行星的 PlanetId（例如 Venus）。</param>
    /// <param name="centerWorldPos">這組雙星系統 root 的世界位置。</param>
    /// <param name="useGlobalTime">是否使用全域 SimulationTime。false = 使用自身 BinaryLocalTime 的 DaysPerSecond。</param>
    /// <param name="daysPerSecond">本地時間 DaysPerSecond（每秒推進幾天），只在 useGlobalTime = false 時有意義。</param>
    /// <param name="viewMode">初始視角模式。</param>
    public BinarySystemInstance CreateBinarySystem(
        PlanetId planet1Id,
        PlanetId planet2Id,
        Vector3 centerWorldPos,
        bool useGlobalTime = false,
        float daysPerSecond = -1f,
        OrbitViewMode viewMode = OrbitViewMode.Heliocentric)
    {
        if (daysPerSecond <= 0f)
        {
            daysPerSecond = defaultDaysPerSecond;
        }

        // 1) 建立 root GameObject
        string rootName = $"BinarySystem_{planet1Id}_{planet2Id}_{systems.Count}";
        GameObject rootGo = new GameObject(rootName);
        Transform rootTransform = rootGo.transform;
        rootTransform.SetParent(systemsParent, worldPositionStays: false);
        rootTransform.position = centerWorldPos;
        rootTransform.rotation = Quaternion.identity;

        // 2) 建立 Planet1 / Planet2 實體
        GameObject planet1Prefab = GetPlanetPrefab(planet1Id);
        GameObject planet2Prefab = GetPlanetPrefab(planet2Id);

        Transform planet1Transform = null;
        Transform planet2Transform = null;

        if (planet1Prefab != null)
        {
            GameObject p1 = Instantiate(planet1Prefab, rootTransform);
            p1.name = $"Planet1_{planet1Id}";
            planet1Transform = p1.transform;
        }
        else
        {
            Debug.LogError($"[BinarySystemManager] Planet1 的 prefab (PlanetId={planet1Id}) 無法取得，也沒有 fallback。");
        }

        if (planet2Prefab != null)
        {
            GameObject p2 = Instantiate(planet2Prefab, rootTransform);
            p2.name = $"Planet2_{planet2Id}";
            planet2Transform = p2.transform;
        }
        else
        {
            Debug.LogError($"[BinarySystemManager] Planet2 的 prefab (PlanetId={planet2Id}) 無法取得，也沒有 fallback。");
        }

        // 3) 掛上 BinaryLocalTime
        BinaryLocalTime localTime = rootGo.AddComponent<BinaryLocalTime>();
        localTime.UseGlobalTime = useGlobalTime;
        if (!useGlobalTime)
        {
            localTime.SetDaysPerSecond(daysPerSecond);
            localTime.SetPaused(false);
        }

        // 4) 掛上 BinaryOrbitController
        BinaryOrbitController orbit = rootGo.AddComponent<BinaryOrbitController>();
        // BinaryOrbitController.Awake 裡會自行嘗試 GetComponent<BinaryLocalTime>()
        orbit.SetPlanetPair(planet1Id, planet2Id);
        orbit.SetWorldOrigin(rootTransform);
        orbit.SetVisualScale(defaultVisualScale);
        orbit.SetViewMode(viewMode);
        if (planet1Transform != null && planet2Transform != null)
        {
            orbit.SetPlanetTransforms(planet1Transform, planet2Transform);
        }

        // 5) 掛上 TraceManager
        TraceManager trace = rootGo.AddComponent<TraceManager>();
        // TraceManager 有 [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
        // 這時 MeshRenderer 已存在，可以設定材質
        if (traceLineMaterial != null)
        {
            var mr = trace.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = traceLineMaterial;
            }
            trace.SetPowGamma(powGamma);
        }

        // 這裡假設你在 TraceManager 裡加了一個 Initialize/SetPlanets/SetTargetCamera 之類的公開方法，
        // 如果還沒有，請稍後看下方「小補充」段落。
        if (planet1Transform != null && planet2Transform != null)
        {
            // 推薦實作一個 public 方法：
            // trace.Initialize(planet1Transform, planet2Transform, targetCamera);
            // 暫時我們直接假設有這個輔助方法：
            InitializeTraceManager(trace, planet1Transform, planet2Transform, targetCamera);
        }

        // Collider
        if (rootGo.GetComponent<BinarySystemCollider>() == null)
        {
            rootGo.AddComponent<CapsuleCollider>();
            // rootGo.AddComponent<CircleCollider2D>();
            var col = rootGo.AddComponent<BinarySystemCollider>();
            col.Initialize(planet1Transform, planet2Transform);
        }
        // Clickabke
        var clickable = rootGo.AddComponent<BinarySystemClickable>();
        clickable.Init(this);

        // 6) 組合成 BinarySystemInstance 並存入列表
        var instance = new BinarySystemInstance
        {
            planet1Id = planet1Id,
            planet2Id = planet2Id,
            root = rootGo,
            rootTransform = rootTransform,
            localTime = localTime,
            orbit = orbit,
            trace = trace,
            planet1Transform = planet1Transform,
            planet2Transform = planet2Transform
        };


        systems.Add(instance);
        
        // Update Dictionary
        rootToIndex[rootGo] = systems.Count - 1;

        if (Camera.main != null)
        {
            // 設定根物體的旋轉為面向相機
            rootTransform.LookAt(Camera.main.transform);
        }
        // 讓創建過程中的旋轉固定，但仍然可以被動態改變
        // 禁用每幀更新根物體的旋轉
        rootTransform.rotation = Quaternion.Euler(rootTransform.eulerAngles.x, rootTransform.eulerAngles.y, 0f);

        UpdateCurrentIndex(systems.Count - 1);

        return instance;
    }

    /// <summary>
    /// 根據 PlanetId 找對應的 prefab；如果沒有，就回傳 fallback。
    /// </summary>
    private GameObject GetPlanetPrefab(PlanetId id)
    {
        foreach (var entry in planetPrefabs)
        {
            if (entry.id == id && entry.prefab != null)
            {
                return entry.prefab;
            }
        }
        return fallbackPlanetPrefab;
    }

    private void SetCurrentTraceMaterialToSelect(bool on)
    {
        if (!HasCurrent) return;
        var currentInst = systems[currentIndex];
        if (on && selectTraceLineVertexColor != null)
        {
            currentInst.trace?.SetBaseColor(selectTraceLineVertexColor);
        }
        else if (!on && traceLineVertexColor != null)
        {
            currentInst.trace?.SetBaseColor(traceLineVertexColor);
        }
    }

    private void UpdateCurrentIndex(int idx)
    {
        if (idx >= systems.Count)
        {
            Debug.LogWarning("[BinarySystemManager] SelectSystem index 超出範圍。");
            return;
        }
        // Change trance material -> normal
        SetCurrentTraceMaterialToSelect(false);
        currentIndex = idx;
        if (currentIndex < 0) return;
        // Change trance material -> select
        SetCurrentTraceMaterialToSelect(true);
        uIController.UpdatePlanetABInfo();
        uIController.UpdateDayPerSecondInfo();
        uIController.UpdateTraceIntervalInfo();
        uIController.UpdateVisualScaleInfo();
        uIController.UpdateRotationInfo();
    }

    /// <summary>
    /// 刪除指定 index 的雙星系統。
    /// </summary>
    public void RemoveSystemAt(int index)
    {
        if (index < 0 || index >= systems.Count)
            return;

        var inst = systems[index];
        if (inst.root != null)
        {
            rootToIndex.Remove(inst.root);
            Destroy(inst.root);
        }

        systems.RemoveAt(index);

        // update index in Dictionary
        for (int i = index; i < systems.Count; i++)
        {
            var s = systems[i];
            if (s != null && s.root != null)
            {
                rootToIndex[s.root] = i;
            }
        }

        // 調整 currentIndex
        if (systems.Count == 0)
        {
            UpdateCurrentIndex(-1);
        }
        else
        {
            UpdateCurrentIndex(Mathf.Clamp(currentIndex, 0, systems.Count - 1));
        }
    }

    /// <summary>
    /// 刪除目前選中的雙星系統。
    /// </summary>
    public void RemoveCurrentSystem()
    {
        if (!HasCurrent) return;
        RemoveSystemAt(currentIndex);
    }

    #endregion

    #region Public API - 選取 / 巡覽

    public void SelectSystem(int index)
    {
        if (index < 0 || index >= systems.Count)
        {
            Debug.LogWarning("[BinarySystemManager] SelectSystem index 超出範圍。");
            return;
        }
        UpdateCurrentIndex(index);
    }

    public void SelectNext()
    {
        if (systems.Count == 0) return;
        UpdateCurrentIndex((currentIndex + 1) % systems.Count);
    }

    public void SelectPrevious()
    {
        if (systems.Count == 0) return;
        UpdateCurrentIndex((currentIndex - 1 + systems.Count) % systems.Count);
    }

    public void SelectSystemByRoot(GameObject root)
    {
        if (root == null) return;

        if (rootToIndex.TryGetValue(root, out int idx))
        {
            UpdateCurrentIndex(idx);
            Debug.Log($"Selected System Idx : {idx}");
        }
    }

    #endregion

    #region Public API - 控制當前系統（時間 / 視角 / 旋轉）

    /// <summary>
    /// 設定當前選中雙星系統的 DaysPerSecond（僅在其 UseGlobalTime = false 時生效）。
    /// </summary>
    public void SetCurrentDaysPerSecond(float days)
    {
        if (!HasCurrent) return;
        var inst = systems[currentIndex];
        if (inst.localTime != null)
        {
            inst.localTime.SetDaysPerSecond(days);
        }
    }

    public float GetCurrentDaysPerSecond()
    {
        if (!HasCurrent) return 0;
        var inst = systems[currentIndex];
        if (inst.localTime != null)
        {
            return inst.localTime.DaysPerSecond;
        }
        return 0;
    }

    public float GetCurrentTimeInterval()
    {
        if (!HasCurrent) return -1;
        var inst = systems[currentIndex];
        if (inst.trace != null)
        {
            return inst.trace.GetTimeInterval();
        }
        return -1;
    }

    public float GetCurrentVisualScale()
    {
        if (!HasCurrent) return 0;
        var inst = systems[currentIndex];
        if (inst.orbit != null)
        {
            return inst.orbit.GetVisualScale();
        }
        return 0;
    }

    public Vector3 GetCurrentRotation()
    {
        if (!HasCurrent) return Vector3.zero;
        var inst = systems[currentIndex];
        return inst.rootTransform.localEulerAngles;
    }

    public void PauseCurrent()
    {
        if (!HasCurrent) return;
        var inst = systems[currentIndex];
        if (inst.localTime != null)
        {
            inst.localTime.SetUseGlobalTime(false);
            inst.localTime.SetPaused(true);
        }
        inst.trace?.SetPaused(true);
    }

    public void ResumeCurrent()
    {
        if (!HasCurrent) return;
        var inst = systems[currentIndex];
        inst.localTime?.SetPaused(false);
        inst.trace?.SetPaused(false);
    }

    public void TogglePauseCurrent()
    {
        if (!HasCurrent) return;
        var inst = systems[currentIndex];
        if (inst.localTime == null) return;
        bool nextPaused = !inst.localTime.IsPaused;
        if (nextPaused)
        {
            inst.localTime.SetUseGlobalTime(false);
        }
        inst.localTime.SetPaused(nextPaused);
        inst.trace?.SetPaused(nextPaused);
    }

    public void SetCurrentJulianDate(double julianDate, bool pauseAfter = true)
    {
        if (!HasCurrent) return;
        var inst = systems[currentIndex];
        if (inst.localTime == null) return;

        inst.localTime.SetUseGlobalTime(false);
        inst.localTime.SetAbsoluteJulianDate(julianDate);
        inst.localTime.SetPaused(pauseAfter);
        inst.trace?.SetPaused(pauseAfter);
    }

    public void SetCurrentElapsedDaysSinceEpoch(double daysSinceEpoch, bool pauseAfter = true)
    {
        SetCurrentJulianDate(OrbitElementLibrary.J2000 + daysSinceEpoch, pauseAfter);
    }

    public void BakeTraceToJulianDate(double targetJulianDate, bool pauseAfter = true, bool clearExistingTrace = false)
    {
        if (!HasCurrent) return;
        var inst = systems[currentIndex];
        if (inst.localTime == null || inst.orbit == null || inst.trace == null) return;

        if (clearExistingTrace)
        {
            inst.trace.ClearTrace();
        }

        inst.localTime.SetUseGlobalTime(false);

        double startJulianDate = inst.localTime.CurrentJulianDate;
        float sampleInterval = inst.trace.GetTimeInterval();
        float daysPerSecond = inst.localTime.DaysPerSecond;

        if (sampleInterval <= 0f || daysPerSecond <= 0f)
        {
            Debug.LogWarning("[BinarySystemManager] 無法補畫軌跡：sampleInterval 或 daysPerSecond <= 0。");
            inst.localTime.SetAbsoluteJulianDate(targetJulianDate);
            inst.localTime.SetPaused(pauseAfter);
            inst.trace.SetPaused(pauseAfter);
            return;
        }

        double stepDays = sampleInterval * daysPerSecond;
        double totalDays = targetJulianDate - startJulianDate;
        double stepSign = (totalDays >= 0.0) ? 1.0 : -1.0;
        int steps = Mathf.FloorToInt((float)(Mathf.Abs((float)totalDays) / (float)stepDays));

        double jd = startJulianDate;
        for (int i = 0; i < steps; i++)
        {
            jd += stepSign * stepDays;
            inst.orbit.EvaluateWorldPositionsAtJulianDate(jd, out var p1World, out var p2World);
            Vector3 p1Local = inst.trace.transform.InverseTransformPoint(p1World);
            Vector3 p2Local = inst.trace.transform.InverseTransformPoint(p2World);
            inst.trace.AddSegment(p1Local, p2Local);
        }

        inst.orbit.EvaluateWorldPositionsAtJulianDate(targetJulianDate, out var p1FinalWorld, out var p2FinalWorld);
        Vector3 p1FinalLocal = inst.trace.transform.InverseTransformPoint(p1FinalWorld);
        Vector3 p2FinalLocal = inst.trace.transform.InverseTransformPoint(p2FinalWorld);
        inst.trace.AddSegment(p1FinalLocal, p2FinalLocal);

        inst.localTime.SetAbsoluteJulianDate(targetJulianDate);
        inst.localTime.SetPaused(pauseAfter);
        inst.trace.SetPaused(pauseAfter);
    }

    public void BakeTraceToElapsedDaysSinceEpoch(double daysSinceEpoch, bool pauseAfter = true, bool clearExistingTrace = false)
    {
        BakeTraceToJulianDate(OrbitElementLibrary.J2000 + daysSinceEpoch, pauseAfter, clearExistingTrace);
    }

    public void BakeTraceByDeltaDays(double deltaDays, bool pauseAfter = true, bool clearExistingTrace = false)
    {
        if (!HasCurrent) return;
        var inst = systems[currentIndex];
        if (inst.localTime == null) return;
        double targetJulianDate = inst.localTime.CurrentJulianDate + deltaDays;
        BakeTraceToJulianDate(targetJulianDate, pauseAfter, clearExistingTrace);
    }

    public void BakeTraceToDateString(string dateText, bool pauseAfter = true, bool clearExistingTrace = false)
    {
        if (!DateToJulianDate.TryParseDateToJulianDate(dateText, out var jd))
        {
            Debug.LogWarning("[BinarySystemManager] 日期格式不正確，請使用 yyyy.MM.dd / yyyy-MM-dd / yyyy/MM/dd。");
            return;
        }
        BakeTraceToJulianDate(jd, pauseAfter, clearExistingTrace);
    }

    public void OffsetCurrentTimeByDays(double days)
    {
        if (!HasCurrent) return;
        var inst = systems[currentIndex];
        inst.localTime?.OffsetJulianDate(days);
    }

    /// <summary>
    /// 設定當前雙星的視角模式（Heliocentric / Planet1Centered / Planet2Centered）。
    /// </summary>
    public void SetCurrentViewMode(OrbitViewMode mode)
    {
        if (!HasCurrent) return;
        var inst = systems[currentIndex];
        inst.trace?.ClearTrace();
        inst.orbit?.SetViewMode(mode);
    }

    /// <summary>
    /// 設定當前雙星的視覺縮放（1 AU = ? world units）。
    /// </summary>
    public void SetCurrentVisualScale(float scale)
    {
        if (!HasCurrent) return;
        var inst = systems[currentIndex];
        inst.orbit?.SetVisualScale(scale);
    }

    /// <summary>
    /// 旋轉當前雙星系統的 root，使整個盤面（行星+軌跡）一起旋轉。
    /// eulerDelta 為局部座標的角度增量（度）。
    /// </summary>
    public void RotateCurrentRoot(Vector3 eulerDelta)
    {
        if (!HasCurrent) return;
        var inst = systems[currentIndex];
        if (inst.rootTransform != null)
        {
            inst.rootTransform.Rotate(eulerDelta, Space.Self);
        }
    }

    public void MoveCurrentByMousePosition(Vector3 cameraPos, Ray mouseRay)
    {
        if (!HasCurrent) return;
        var inst = systems[currentIndex];
        if (inst.rootTransform != null)
        {
            Vector3 targetPosition = mouseRay.GetPoint(Vector3.Distance(cameraPos, inst.rootTransform.position));
            inst.rootTransform.position = targetPosition;
        }
    }

    public void MoveCurrentRoot(Vector3 newPos)
    {
        if (!HasCurrent) return;
        var inst = systems[currentIndex];
        if (inst.rootTransform != null)
        {
            inst.rootTransform.position = newPos;
        }
    }

    public void SetCurrentTraceInterval(float time)
    {
        if (!HasCurrent) return;
        var inst = systems[currentIndex];
        inst.trace?.SetSampleInterval(time);
    }

    public void SetCurrentRotation(float x, float y, float z)
    {
        if (!HasCurrent) return;
        var inst = systems[currentIndex];
        inst.rootTransform.localRotation = Quaternion.Euler(x, y, z);
    }

    #endregion

    #region Private helper for TraceManager 初始化

    /// <summary>
    /// 幫 TraceManager 設定行星 Transform 和目標相機。
    /// 
    /// ⚠️ 這個輔助函式假設你在 TraceManager 裡有對應的 public 方法可呼叫；
    /// 如果目前你的 TraceManager 只有 private [SerializeField]，可以簡單加：
    /// 
    /// public void Initialize(Transform p1, Transform p2, Camera cam) {
    ///     planet1Transform = p1;
    ///     planet2Transform = p2;
    ///     targetCamera = cam;
    /// }
    /// </summary>
    private void InitializeTraceManager(TraceManager trace, Transform p1, Transform p2, Camera cam)
    {
        if (trace == null) return;

        // 這裡我假設你會在 TraceManager 裡手動加這個方法：
        // public void Initialize(Transform p1, Transform p2, Camera cam)
        // 為了讓這份 Manager 保持乾淨，不使用反射或存取 private 欄位。
        trace.Initialize(p1, p2, cam);
    }

    #endregion
}
