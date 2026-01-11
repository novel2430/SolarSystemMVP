using UnityEngine;

/// <summary>
/// 控制「單一雙星系統」的時間軸。
/// 
/// 功能定位：
/// - 提供一個當前的 Julian Date（CurrentJulianDate），給雙星軌道控制腳本使用。
/// - 可選擇：
///   * 使用全域 SimulationTime（useGlobalTime = true）
///   * 使用自己的本地時間軸（useGlobalTime = false）
/// - 本地時間軸現在採用「DaysPerSecond 模式」：
///   daysPerSecond = 每 1 秒真實時間要推進多少「天」的天文時間。
///   例如：
///     daysPerSecond = 1   ➜ 1 秒 = 1 天
///     daysPerSecond = 30  ➜ 1 秒 = 30 天
///     daysPerSecond = 365 ➜ 1 秒 = 1 年
/// </summary>
public class BinaryLocalTime : MonoBehaviour
{
    #region Inspector fields

    [Header("時間來源模式")]
    [Tooltip("若為 true，直接跟隨全域 SimulationTime；若為 false，使用自己的本地時間軸。")]
    [SerializeField] private bool useGlobalTime = false;

    [Tooltip("全域時間來源（可選）。若 useGlobalTime = true 而未指定，Awake 會自動 FindObjectOfType<SimulationTime>()。")]
    [SerializeField] private SimulationTime globalSimulationTime;

    [Header("本地時間軸初始設定（只在 useGlobalTime = false 時生效）")]
    [Tooltip("起始 Julian Date。若 leaveZeroAndUseGlobalNow 為真且為 0，則會在 Start 時用 global time 當起點。")]
    [SerializeField] private double initialJulianDate = 0.0;

    [Tooltip("若為 true 且 initialJulianDate 為 0，會在 Start 時從 global SimulationTime 取得當下 JD 作為起點。")]
    [SerializeField] private bool leaveZeroAndUseGlobalNow = true;

    [Header("本地時間軸執行參數（DaysPerSecond 模式）")]
    [Tooltip("每 1 秒真實時間要推進多少『天』。\n例如：1=一天/秒，30=30天/秒，365=一年/秒。")]
    [SerializeField] private float daysPerSecond = 10f;

    [Tooltip("起始時是否處於暫停狀態（只影響本地時間模式）。")]
    [SerializeField] private bool startPaused = false;

    [Header("偵錯輸出（唯讀）")]
    [Tooltip("僅供 Inspector 觀察，目前這一組雙星系統使用的 Julian Date。")]
    [SerializeField] private double currentJulianDateDebug;

    #endregion

    #region Private state

    private bool isPaused;
    private bool hasInitialized = false;

    #endregion

    #region Public properties

    /// <summary>
    /// 目前這一組雙星是否使用全域 SimulationTime。
    /// true = 跟隨 globalSimulationTime。
    /// false = 使用本地時間軸。
    /// </summary>
    public bool UseGlobalTime
    {
        get => useGlobalTime;
        set => SetUseGlobalTime(value, resetToGlobalNowIfSwitchToGlobal: true);
    }

    /// <summary>
    /// 目前這一組雙星用來計算 Kepler 軌道的 Julian Date。
    /// Orbit Controller 應該使用這個值。
    /// </summary>
    public double CurrentJulianDate => currentJulianDateDebug;

    /// <summary>
    /// 本地時間軸是否暫停（僅在 useGlobalTime = false 時有意義）。
    /// </summary>
    public bool IsPaused => isPaused;

    /// <summary>
    /// 每秒推進多少「天」的天文時間（DaysPerSecond）。
    /// 只在 useGlobalTime = false 且未暫停時實際影響時間流逝速度。
    /// </summary>
    public float DaysPerSecond
    {
        get => daysPerSecond;
        set => daysPerSecond = Mathf.Max(0f, value);
    }

    /// <summary>
    /// ⚠️ 舊版相容用：原本的 LocalTimeScale。
    /// 現在已改為直接對應 DaysPerSecond，僅保留給舊程式呼叫。
    /// </summary>
    [System.Obsolete("BinaryLocalTime 已改為 DaysPerSecond 模式，請改用 DaysPerSecond / SetDaysPerSecond。")]
    public float LocalTimeScale
    {
        get => daysPerSecond;
        set => daysPerSecond = Mathf.Max(0f, value);
    }

    #endregion

    #region Unity lifecycle

    private void Awake()
    {
        if (globalSimulationTime == null)
        {
            globalSimulationTime = FindObjectOfType<SimulationTime>();
            if (globalSimulationTime == null)
            {
                Debug.LogWarning("[BinaryLocalTime] 找不到全域 SimulationTime。若 UseGlobalTime = true，將無法跟隨全域時間。");
            }
        }

        isPaused = startPaused;
    }

    private void Start()
    {
        InitializeTimeOnce();
    }

    private void Update()
    {
        if (!hasInitialized)
        {
            InitializeTimeOnce();
        }

        if (useGlobalTime)
        {
            UpdateFromGlobal();
        }
        else
        {
            UpdateLocal();
        }
    }

    #endregion

    #region Initialization

    /// <summary>
    /// 僅在第一次使用前初始化一次 currentJulianDate。
    /// </summary>
    private void InitializeTimeOnce()
    {
        if (hasInitialized)
            return;

        hasInitialized = true;

        if (useGlobalTime)
        {
            if (globalSimulationTime != null)
            {
                currentJulianDateDebug = globalSimulationTime.GetCurrentJulianDate();
            }
            else
            {
                // 沒有 global 時，只能 fallback 成 initial 或 0。
                currentJulianDateDebug = (initialJulianDate != 0.0) ? initialJulianDate : 0.0;
            }
        }
        else
        {
            // 使用本地時間軸
            if (initialJulianDate != 0.0)
            {
                currentJulianDateDebug = initialJulianDate;
            }
            else if (leaveZeroAndUseGlobalNow && globalSimulationTime != null)
            {
                currentJulianDateDebug = globalSimulationTime.GetCurrentJulianDate();
            }
            else
            {
                currentJulianDateDebug = 0.0;
            }
        }
    }

    #endregion

    #region Update logic

    /// <summary>
    /// 在 useGlobalTime = true 時，每幀從 globalSimulationTime 讀取當前 JD。
    /// </summary>
    private void UpdateFromGlobal()
    {
        if (globalSimulationTime == null)
        {
            // 找不到全域時間來源，只能沿用上一幀的值。
            return;
        }

        currentJulianDateDebug = globalSimulationTime.GetCurrentJulianDate();
    }

    /// <summary>
    /// 在 useGlobalTime = false 時，用 DaysPerSecond 推進本地時間軸。
    /// </summary>
    private void UpdateLocal()
    {
        if (isPaused || daysPerSecond <= 0f)
            return;

        // DaysPerSecond 模式：
        // deltaDays = deltaTime(秒) * daysPerSecond(天/秒)
        double deltaDays = (double)Time.deltaTime * (double)daysPerSecond;
        currentJulianDateDebug += deltaDays;
    }

    #endregion

    #region Public control API

    /// <summary>
    /// 切換是否使用全域 SimulationTime。
    /// 如果從 local → global 且 resetToGlobalNowIfSwitchToGlobal = true，
    /// 會在切換當下把當前 JD 重設為 globalSimulationTime 的當前值。
    /// </summary>
    public void SetUseGlobalTime(bool useGlobal, bool resetToGlobalNowIfSwitchToGlobal = true)
    {
        if (useGlobalTime == useGlobal)
            return;

        useGlobalTime = useGlobal;

        if (useGlobalTime && resetToGlobalNowIfSwitchToGlobal && globalSimulationTime != null)
        {
            currentJulianDateDebug = globalSimulationTime.GetCurrentJulianDate();
        }
    }

    /// <summary>
    /// 將本地時間軸設為暫停 / 解除暫停。
    /// 僅在 useGlobalTime = false 時有作用。
    /// </summary>
    public void SetPaused(bool paused)
    {
        isPaused = paused;
    }

    /// <summary>
    /// 切換暫停狀態（僅本地時間模式有作用）。
    /// </summary>
    public void TogglePause()
    {
        isPaused = !isPaused;
    }

    /// <summary>
    /// 設定本地時間軸的 DaysPerSecond。
    /// </summary>
    public void SetDaysPerSecond(float days)
    {
        DaysPerSecond = days;
    }

    /// <summary>
    /// ⚠️ 舊版相容用：原本的 SetLocalTimeScale。
    /// 現在被視為直接設定 DaysPerSecond。
    /// </summary>
    [System.Obsolete("BinaryLocalTime 已改為 DaysPerSecond 模式，請改用 SetDaysPerSecond。")]
    public void SetLocalTimeScale(float scale)
    {
        SetDaysPerSecond(scale);
    }

    /// <summary>
    /// 直接把目前的 Julian Date 設定成指定值。
    /// 不論是在 global 模式或 local 模式都會立即生效，
    /// 但在 global 模式下，下幀仍然會被 globalSimulationTime 覆蓋。
    /// 一般建議在 useGlobalTime = false 時使用。
    /// </summary>
    public void SetAbsoluteJulianDate(double jd)
    {
        currentJulianDateDebug = jd;
    }

    /// <summary>
    /// 讓當前 Julian Date 相對偏移指定的「天數」。
    /// 正數 = 往未來，負數 = 倒帶。
    /// </summary>
    public void OffsetJulianDate(double deltaDays)
    {
        currentJulianDateDebug += deltaDays;
    }

    /// <summary>
    /// 如果有 globalSimulationTime，將當前 JD 重設為全域時間的當下，
    /// 同時會把 useGlobalTime 設為 false（即從此用這個時刻當起點自行演化）。
    /// </summary>
    public void DetachFromGlobalAndStartFromNow()
    {
        if (globalSimulationTime != null)
        {
            currentJulianDateDebug = globalSimulationTime.GetCurrentJulianDate();
        }
        useGlobalTime = false;
    }

    /// <summary>
    /// 將當前 JD 重設為 globalSimulationTime 的當下（若存在），
    /// 並保持 useGlobalTime = true。
    /// </summary>
    public void ResetToGlobalNow()
    {
        if (globalSimulationTime != null)
        {
            currentJulianDateDebug = globalSimulationTime.GetCurrentJulianDate();
        }
    }

    #endregion
}
