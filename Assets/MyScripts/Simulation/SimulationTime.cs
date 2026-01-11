using UnityEngine;

/// <summary>
/// 負責管理「模擬時間」的元件。
/// - 以「天」為單位計算經過時間（simulationDays）
/// - 提供一個 timeScale，控制「一秒現實時間 = 幾天模擬時間」
/// - 可以被其他腳本（OrbitSimulationManager 等）呼叫，取得目前的 Julian Date。
/// </summary>
public class SimulationTime : MonoBehaviour
{
    [Header("時間速度設定")]
    [Tooltip("一秒現實時間要模擬幾天。數值越大，行星跑得越快。")]
    [SerializeField] private float timeScaleDaysPerSecond = 10f;

    [Header("初始時間設定")]
    [Tooltip("從軌道參考 epoch 開始已經過了多少天（通常 0 就好）。")]
    [SerializeField] private double initialSimulationDays = 0.0;

    [Tooltip("對應軌道元素使用的 epoch（Julian Date）。預設是 J2000 = 2451545.0。")]
    [SerializeField] private double epochJulianDate = OrbitElementLibrary.J2000;

    // 目前模擬時間（單位：天），從 epoch 開始累積
    private double simulationDays;

    // 是否暫停模擬
    private bool isPaused = false;

    /// <summary>
    /// 目前模擬時間（天）。
    /// </summary>
    public double SimulationDays => simulationDays;

    /// <summary>
    /// 目前對應的 Julian Date = epochJulianDate + simulationDays。
    /// </summary>
    public double CurrentJulianDate => epochJulianDate + simulationDays;

    /// <summary>
    /// 當前是否處於暫停狀態。
    /// </summary>
    public bool IsPaused => isPaused;

    private void Awake()
    {
        // 初始化模擬時間
        simulationDays = initialSimulationDays;
    }

    private void Update()
    {
        if (isPaused)
            return;

        // 將實際時間換算成「模擬天數」
        // timeScaleDaysPerSecond = 每秒模擬多少天
        double deltaDays = Time.deltaTime * timeScaleDaysPerSecond;
        simulationDays += deltaDays;
    }

    /// <summary>
    /// 取得目前模擬時間（天）。
    /// </summary>
    public double GetSimulationDays()
    {
        return simulationDays;
    }

    /// <summary>
    /// 取得目前對應的 Julian Date。
    /// 通常 OrbitSimulationManager 會用這個餵給 KeplerOrbitSolver。
    /// </summary>
    public double GetCurrentJulianDate()
    {
        return epochJulianDate + simulationDays;
    }

    /// <summary>
    /// 設定時間倍率（每秒模擬幾天）。
    /// 可被 UI Slider 呼叫。
    /// </summary>
    public void SetTimeScale(float daysPerSecond)
    {
        timeScaleDaysPerSecond = Mathf.Max(0f, daysPerSecond);
    }

    /// <summary>
    /// 讀取目前時間倍率（每秒模擬幾天）。
    /// </summary>
    public float GetTimeScale()
    {
        return timeScaleDaysPerSecond;
    }

    /// <summary>
    /// 暫停模擬時間。
    /// </summary>
    public void Pause()
    {
        isPaused = true;
    }

    /// <summary>
    /// 恢復模擬時間。
    /// </summary>
    public void Resume()
    {
        isPaused = false;
    }

    /// <summary>
    /// 切換暫停 / 進行狀態。
    /// 可以綁在一個 UI Button 上。
    /// </summary>
    public void TogglePause()
    {
        isPaused = !isPaused;
    }

    /// <summary>
    /// 重設模擬時間。
    /// 預設回到 initialSimulationDays，也可指定新的起始天數。
    /// </summary>
    public void ResetTime(double newSimulationDays = 0.0)
    {
        simulationDays = newSimulationDays;
    }

    /// <summary>
    /// 如果你想在遊戲中「快轉幾天」或「往後跳幾天」，可以用這個。
    /// 正數 = 往未來，負數 = 往過去。
    /// </summary>
    public void AddSimulationDays(double deltaDays)
    {
        simulationDays += deltaDays;
    }
}
