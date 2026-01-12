using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Globalization;

public class UIController : MonoBehaviour
{

    public ChoosePlanetDropDown choosePlanetDropDown;

    public Slider dayPerSecondSlider;
    public TMP_Text dayPerSecondText;

    public Slider traceIntervalSlider;
    public TMP_Text traceIntervalText;

    public Slider visualScaleSlider;
    public TMP_Text visualScaleText;

    public Slider rotationXSlider;

    public Slider rotationYSlider;

    public Slider rotationZSlider;

    public BinarySystemManager manager;

    public TMP_InputField elapsedDaysInput;
    public TMP_InputField julianDateInput;
    public TMP_InputField dateInput;
    public bool pauseAfterSetTime = true;
    public bool clearTraceBeforeBake = false;

    public GameObject controllerCanvas;

    public float spawnDistance = 40f;

    public bool isControllerBordOpen = false;

    public float dayPerSecondDefualtValue = 30f;
    public float traceIntervalDefualtValue = 0.05f;
    public float visualScaleDefualtValue = 10f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        // DayPerSecondSlider
        dayPerSecondSlider.interactable = false;
        dayPerSecondSlider.minValue = 10f;
        dayPerSecondSlider.maxValue = 365f;
        dayPerSecondSlider.value = dayPerSecondDefualtValue;
        dayPerSecondSlider.onValueChanged.AddListener(OnDayPerSecondSliderValueChanged);
        SetDayPerSecondValueText(dayPerSecondDefualtValue);
        // TraceIntervalSlider
        traceIntervalSlider.interactable = false;
        traceIntervalSlider.minValue = 0.01f;
        traceIntervalSlider.maxValue = 0.1f;
        traceIntervalSlider.value = traceIntervalDefualtValue;
        traceIntervalSlider.onValueChanged.AddListener(TraceIntervalSliderValueChanged);
        SetTraceIntervalValueText(traceIntervalDefualtValue);
        // VisualScaleSlider 
        visualScaleSlider.interactable = false;
        visualScaleSlider.minValue = 1f;
        visualScaleSlider.maxValue = 20f;
        visualScaleSlider.value = visualScaleDefualtValue;
        visualScaleSlider.onValueChanged.AddListener(VisualScaleSliderValueChanged);
        SetVisualScaleValueText(visualScaleDefualtValue);

        rotationXSlider.interactable = false;
        rotationXSlider.minValue = 0f;
        rotationXSlider.maxValue = 360f;
        rotationXSlider.value = 0f;
        rotationXSlider.onValueChanged.AddListener(RotationSliderValueChanges);

        rotationYSlider.interactable = false;
        rotationYSlider.minValue = 0f;
        rotationYSlider.maxValue = 360f;
        rotationYSlider.value = 0f;
        rotationYSlider.onValueChanged.AddListener(RotationSliderValueChanges);

        rotationZSlider.interactable = false;
        rotationZSlider.minValue = 0f;
        rotationZSlider.maxValue = 360f;
        rotationZSlider.value = 0f;
        rotationZSlider.onValueChanged.AddListener(RotationSliderValueChanges);

    }

    // Update is called once per frame
    void Update()
    {
    }

    private void CreateOneSystem(ChoosePlanetDropDown choosePlanetDropDown, BinarySystemManager systemManager)
    {
        PlanetId planet1Id = choosePlanetDropDown.GetPlanetAID();
        PlanetId planet2Id = choosePlanetDropDown.GetPlanetBID();
        Vector3 centerPos = Camera.main.transform.position + (Camera.main.transform.forward * spawnDistance);
        // Vector3 centerPos = new Vector3(0, 0, 0); // 將它們創建在原點
        // 調用 CreateBinarySystem 方法創建新的雙星系統
        if (systemManager != null)
            systemManager.CreateBinarySystem(planet1Id, planet2Id, centerPos);
    }

    private void SetDayPerSecondValueText(float value)
    {
        dayPerSecondText.text = $"Day Per Second: {value:F2}";
    }

    private void SetTraceIntervalValueText(float value)
    {
        traceIntervalText.text = $"Line Interval: {value:F3}";
    }

    private void SetVisualScaleValueText(float value)
    {
        visualScaleText.text = $"Visual Scale: {value:F2}";
    }

    private void OnDayPerSecondSliderValueChanged(float value)
    {
        manager.SetCurrentDaysPerSecond(value);
        SetDayPerSecondValueText(value);
    }

    private void TraceIntervalSliderValueChanged(float value)
    {
        manager.SetCurrentTraceInterval(value);
        SetTraceIntervalValueText(value);
    }

    private void VisualScaleSliderValueChanged(float value)
    {
        manager.SetCurrentVisualScale(value);
        SetVisualScaleValueText(value);
    }

    private void RotationSliderValueChanges(float value)
    {
        Debug.Log("HIHIHI -----");
        var rotX = rotationXSlider.value;
        var rotY = rotationYSlider.value;
        var rotZ = rotationZSlider.value;
        manager.SetCurrentRotation(rotX, rotY, rotZ);
    }

    public void UpdateDayPerSecondInfo()
    {
        if (manager != null && manager.CurrentIndex >= 0)
        {
            var res = manager.GetCurrentDaysPerSecond();
            dayPerSecondSlider.interactable = true;
            if (res > 0 && res != dayPerSecondSlider.value)
            {
                dayPerSecondSlider.SetValueWithoutNotify(res);
                SetDayPerSecondValueText(res);
            }
        }
    }

    public void UpdateTraceIntervalInfo()
    {
        if (manager != null && manager.CurrentIndex >= 0)
        {
            var res = manager.GetCurrentTimeInterval();
            traceIntervalSlider.interactable = true;
            if (res > 0 && res != traceIntervalSlider.value)
            {
                traceIntervalSlider.SetValueWithoutNotify(res);
                SetTraceIntervalValueText(res);
            }
        }
    }

    public void UpdateVisualScaleInfo()
    {
        if (manager != null && manager.CurrentIndex >= 0)
        {
            var res = manager.GetCurrentVisualScale();
            visualScaleSlider.interactable = true;
            if (res > 0 && res != visualScaleSlider.value)
            {
                visualScaleSlider.SetValueWithoutNotify(res);
                SetVisualScaleValueText(res);
            }
        }
    }

    public void UpdatePlanetABInfo()
    {
        if (manager != null && manager.CurrentIndex >= 0)
        {
            var p1 = manager.CurrentSystem.planet1Id;
            var p2 = manager.CurrentSystem.planet2Id;
            choosePlanetDropDown.SetPlanetA(p1);
            choosePlanetDropDown.SetPlanetB(p2);
        }
    }

    public void UpdateRotationInfo()
    {
        if (manager != null && manager.CurrentIndex >= 0)
        {
            var rot = manager.GetCurrentRotation();
            Debug.Log($"{rot}");
            rotationZSlider.interactable = true;
            rotationZSlider.SetValueWithoutNotify(Mathf.Abs(rot.z));
            rotationYSlider.interactable = true;
            rotationYSlider.SetValueWithoutNotify(Mathf.Abs(rot.y));
            rotationXSlider.interactable = true;
            rotationXSlider.SetValueWithoutNotify(Mathf.Abs(rot.x));
        }
    }

    public void CreateSystem()
    {
        if (choosePlanetDropDown != null && manager != null)
        {
            CreateOneSystem(choosePlanetDropDown, manager);
        }
    }

    public void RemoveCurrentSystem()
    {
        if (manager != null) manager.RemoveCurrentSystem();
    }

    public void ToggleControllerCanvas()
    {
        if (isControllerBordOpen)
        {
            controllerCanvas.SetActive(false);
            isControllerBordOpen = false;
        }
        else
        {
            controllerCanvas.SetActive(true);
            isControllerBordOpen = true;
        }
    }

    public void SetCurrentViewModeHeliocentric()
    {
        if (manager != null)
        {
            manager.SetCurrentViewMode(OrbitViewMode.Heliocentric);
        }
    }

    public void SetCurrentViewModePlanetA()
    {
        if (manager != null)
        {
            manager.SetCurrentViewMode(OrbitViewMode.Planet1Centered);
        }
    }

    public void SetCurrentViewModePlanetB()
    {
        if (manager != null)
        {
            manager.SetCurrentViewMode(OrbitViewMode.Planet2Centered);
        }
    }

    public void SetCurrentTimeByElapsedDays()
    {
        if (manager == null || elapsedDaysInput == null) return;
        if (TryParseDouble(elapsedDaysInput.text, out var days))
        {
            manager.OffsetCurrentTimeByDays(days);
            manager.PauseCurrent();
        }
    }

    public void BakeTraceToElapsedDays()
    {
        if (manager == null || elapsedDaysInput == null) return;
        if (TryParseDouble(elapsedDaysInput.text, out var days))
        {
            manager.BakeTraceByDeltaDays(days, pauseAfterSetTime, clearTraceBeforeBake);
            manager.PauseCurrent();
        }
    }

    public void SetCurrentTimeByJulianDate()
    {
        if (manager == null || julianDateInput == null) return;
        if (TryParseDouble(julianDateInput.text, out var jd))
        {
            manager.SetCurrentJulianDate(jd, pauseAfterSetTime);
        }
    }

    public void BakeTraceToJulianDate()
    {
        if (manager == null || julianDateInput == null) return;
        if (TryParseDouble(julianDateInput.text, out var jd))
        {
            manager.BakeTraceToJulianDate(jd, pauseAfterSetTime, clearTraceBeforeBake);
        }
    }

    public void BakeTraceToDate()
    {
        if (manager == null || dateInput == null) return;
        manager.BakeTraceToDateString(dateInput.text, pauseAfterSetTime, clearTraceBeforeBake);
    }

    public void PauseCurrentSystem()
    {
        if (manager == null) return;
        manager.PauseCurrent();
    }

    public void ResumeCurrentSystem()
    {
        if (manager == null) return;
        manager.ResumeCurrent();
    }

    public void TogglePauseCurrentSystem()
    {
        if (manager == null) return;
        manager.TogglePauseCurrent();
    }

    private static bool TryParseDouble(string text, out double value)
    {
        return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value)
            || double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value);
    }
}
