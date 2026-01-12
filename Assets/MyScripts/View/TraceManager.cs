using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 使用單一 Mesh 實作「雙星連線粗線雲」：
/// - 每隔一段時間記錄一條 segment：planet1 ↔ planet2
/// - 將每條 segment 轉成一個對著相機的細長 quad（兩個三角形）
/// - 透過 lineThickness 控制粗細，MeshRenderer 材質可用任意 Lit/Unlit shader
/// 
/// 現在 segments 內存的是「相對於 TraceManager.transform 的 local 座標」，
/// 這樣不管 TraceManager 或其 parent 怎麼移動/旋轉，線都能跟著行星中心對齊。
/// </summary>
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class TraceManager : MonoBehaviour
{
    #region Data types

    private struct Segment
    {
        public Vector3 a; // local space
        public Vector3 b; // local space
    }

    #endregion

    #region Inspector fields

    [Header("來源行星 Transform")]
    [Tooltip("行星1的 Transform（例如地球，對應 ViewFrameController 的 planet1Transform）。")]
    [SerializeField] private Transform planet1Transform;

    [Tooltip("行星2的 Transform（例如金星，對應 ViewFrameController 的 planet2Transform）。")]
    [SerializeField] private Transform planet2Transform;

    [Header("取樣設定")]
    [Tooltip("兩次記錄 current line 的時間間隔（秒）。數值越小線越密。")]
    [SerializeField] private float sampleInterval = 0.05f;

    [Tooltip("最多保留多少條線段（0 或負數 = 不限制，但建議控制在幾千條內）。")]
    [SerializeField] private int maxSegments = 2000;

    [Header("線條外觀")]
    [Tooltip("線段的世界空間厚度（單位：Unity units）。")]
    [SerializeField] private float lineThickness = 0.05f;

    [Tooltip("用來決定線段朝向的相機。如果為空，會自動使用 Camera.main。")]
    [SerializeField] private Camera targetCamera;

    [Header("當前瞬間連線（可選，用於高亮現在的 segment）")]
    [Tooltip("如果指定，會用這個 LineRenderer 畫當前瞬間 planet1 ↔ planet2 的連線。")]
    [SerializeField] private LineRenderer currentLineRenderer;

    [Header("重建 Mesh 的策略（簡單優化）")]
    [Tooltip("若為 true：每幀都重建整個線段 mesh（邏輯最簡單）。")]
    [SerializeField] private bool alwaysRebuildMesh = true;

    [Tooltip("若 alwaysRebuildMesh = false，當相機旋轉超過此角度(度)時才觸發重建。0 或負數 = 關閉角度觸發。")]
    [SerializeField] private float cameraRebuildAngleThreshold = 0.5f;

    [Tooltip("是否每次重建後都呼叫 RecalculateBounds。關閉可略省一點 CPU，但要自行確保 bounds 足夠大。")]
    [SerializeField] private bool recalcBoundsEveryRebuild = true;

    [Tooltip("若不每次 RecalculateBounds，可指定一個固定的 AABB 尺寸（local space）。")]
    [SerializeField] private Bounds fixedBounds = new Bounds(Vector3.zero, Vector3.one * 100f);



    // Dynamic Color Stuff
    [Header("顏色 / 亮度（Vertex Color）")]
    [SerializeField] private bool useVertexColor = true;

    [Tooltip("基礎顏色（會再乘上亮度係數）。")]
    [SerializeField] private Color baseColor = new Color(r: 0, g: 255, b: 108);

    [Tooltip("最舊線段亮度倍率。")]
    [SerializeField] private float oldestIntensity = 0.1f;
    [SerializeField] private float oldestAlpha = 0.1f;

    [Tooltip("最新線段亮度倍率。")]
    [SerializeField] private float newestIntensity = 10f;
    [SerializeField] private float newestAlpha = 1f;
    [SerializeField] private float powGamma = 30f;

    [Tooltip("若指定，會用 Gradient 覆蓋 baseColor * intensity（用 t=線段新舊程度）。")]
    [SerializeField] private Gradient colorOverAge;


    #endregion

    #region Private fields

    private readonly List<Color> colors = new List<Color>();

    private readonly List<Segment> segments = new List<Segment>();

    private Mesh lineMesh;
    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<int> indices = new List<int>();

    private float timeSinceLastSample = 0f;

    // 簡單的相機角度變化檢測
    private Vector3 lastCamForward;
    private bool hasLastCamForward = false;

    // 當前是否需要重建 mesh 的旗標
    private bool meshDirty = false;
    private bool isPaused = false;

    #endregion

    #region Unity lifecycle

    private void Awake()
    {
        var meshFilter = GetComponent<MeshFilter>();
        lineMesh = new Mesh();
        lineMesh.name = "ThickTraceLinesMesh";
        lineMesh.MarkDynamic();
        meshFilter.sharedMesh = lineMesh;

        if (currentLineRenderer != null)
        {
            currentLineRenderer.positionCount = 2;
        }

        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }
    }

    private void LateUpdate()
    {
        if (planet1Transform == null || planet2Transform == null)
            return;

        // 1) 取得當前兩顆行星的世界座標
        Vector3 p1World = planet1Transform.position;
        Vector3 p2World = planet2Transform.position;

        // 2) 當前瞬間連線（可選，高亮用，保持世界座標）
        if (currentLineRenderer != null)
        {
            currentLineRenderer.positionCount = 2;
            currentLineRenderer.SetPosition(0, p1World);
            currentLineRenderer.SetPosition(1, p2World);
        }

        // 3) 取樣 segment（按照 sampleInterval）
        if (!isPaused)
        {
            timeSinceLastSample += Time.deltaTime;
            if (timeSinceLastSample >= sampleInterval)
            {
                timeSinceLastSample = 0f;

                // ★ 修改：將世界座標轉成 TraceManager 的 local space 存進 segments
                Vector3 p1Local = transform.InverseTransformPoint(p1World);
                Vector3 p2Local = transform.InverseTransformPoint(p2World);
                AddSegment(p1Local, p2Local);

                meshDirty = true;
            }
        }

        // 4) 若設定為「每幀重建」，直接重建並 return
        if (alwaysRebuildMesh)
        {
            if (segments.Count > 0 && lineThickness > 0f && targetCamera != null)
            {
                RebuildMesh();
            }
            return;
        }

        // 5) 可選：用相機角度變化觸發重建（簡單優化，這裡仍然用世界 forward 即可）
        if (targetCamera == null)
        {
            targetCamera = Camera.main;
        }

        if (targetCamera != null && cameraRebuildAngleThreshold > 0f)
        {
            Vector3 camForward = targetCamera.transform.forward;
            if (!hasLastCamForward)
            {
                lastCamForward = camForward;
                hasLastCamForward = true;
            }
            else
            {
                float angle = Vector3.Angle(lastCamForward, camForward);
                if (angle >= cameraRebuildAngleThreshold)
                {
                    meshDirty = true;
                    lastCamForward = camForward;
                }
            }
        }

        // 6) 若此幀有任何原因讓 meshDirty，則重建一次
        if (meshDirty && segments.Count > 0 && lineThickness > 0f && targetCamera != null)
        {
            RebuildMesh();
            meshDirty = false;
        }
    }

    #endregion

    #region Public API

    // 放在 TraceManager 類別裡（任意位置，region 不重要）
    public void Initialize(Transform p1, Transform p2, Camera cam)
    {
        planet1Transform = p1;
        planet2Transform = p2;

        if (cam != null)
        {
            targetCamera = cam;
        }
    }

    /// <summary>
    /// 從外部手動新增一條 segment。
    /// 注意：a、b 預期是「TraceManager.transform 的 local 座標」。
    /// </summary>
    public void AddSegment(Vector3 a, Vector3 b)
    {
        segments.Add(new Segment { a = a, b = b });

        if (maxSegments > 0 && segments.Count > maxSegments)
        {
            int extra = segments.Count - maxSegments;
            segments.RemoveRange(0, extra);
        }

        meshDirty = true;
    }

    public void ClearTrace()
    {
        segments.Clear();
        vertices.Clear();
        indices.Clear();
        colors.Clear();
        lineMesh.Clear();
        meshDirty = false;
    }

    public void SetLineThickness(float thickness)
    {
        lineThickness = Mathf.Max(0f, thickness);
        meshDirty = true;
    }

    public void SetSampleInterval(float interval)
    {
        sampleInterval = Mathf.Max(0.001f, interval);
    }

    public void SetMaxSegments(int max)
    {
        maxSegments = max;
        if (maxSegments > 0 && segments.Count > maxSegments)
        {
            int extra = segments.Count - maxSegments;
            segments.RemoveRange(0, extra);
            meshDirty = true;
        }
    }

    public void SetPowGamma(float newGamma)
    {
        powGamma = Mathf.Max(0, newGamma);
    }

    public void SetBaseColor(Color newColor)
    {
        baseColor = newColor;
    }

    public void SetPaused(bool paused)
    {
        isPaused = paused;
    }

    public bool IsPaused()
    {
        return isPaused;
    }

    #endregion

    #region Core mesh building

    private void RebuildMesh()
    {
        lineMesh.Clear();

        int segmentCount = segments.Count;
        if (segmentCount == 0 || lineThickness <= 0f)
            return;

        if (targetCamera == null)
        {
            targetCamera = Camera.main;
            if (targetCamera == null)
                return;
        }

        vertices.Clear();
        indices.Clear();

        vertices.Capacity = segmentCount * 4;
        indices.Capacity = segmentCount * 6;

        colors.Clear();
        colors.Capacity = segmentCount * 4;

        float halfThickness = lineThickness * 0.5f;

        // ★ 修改：相機位置也轉成 TraceManager 的 local space
        Vector3 camPosLocal = transform.InverseTransformPoint(targetCamera.transform.position);

        for (int i = 0; i < segmentCount; i++)
        {
            Segment s = segments[i];
            Vector3 a = s.a; // local
            Vector3 b = s.b; // local

            // 線段方向
            Vector3 dir = b - a;
            float lenSq = dir.sqrMagnitude;
            if (lenSq <= 1e-6f)
                continue;

            dir /= Mathf.Sqrt(lenSq); // normalize

            // 用線段中點計算 "towards camera" 比較穩
            Vector3 mid = 0.5f * (a + b);
            Vector3 toCam = camPosLocal - mid;
            float toCamLenSq = toCam.sqrMagnitude;
            if (toCamLenSq <= 1e-6f)
            {
                toCam = Vector3.up;
                toCamLenSq = 1f;
            }
            toCam /= Mathf.Sqrt(toCamLenSq);

            // side = 垂直於線段 + 相機方向，用來當線條寬度方向
            Vector3 side = Vector3.Cross(dir, toCam);
            float sideLenSq = side.sqrMagnitude;
            if (sideLenSq <= 1e-6f)
            {
                side = Vector3.Cross(dir, Vector3.up);
                sideLenSq = side.sqrMagnitude;
                if (sideLenSq <= 1e-6f)
                    continue;
            }
            side /= Mathf.Sqrt(sideLenSq);

            Vector3 offset = side * halfThickness;

            // 以原本 a-b 線為中心，左右各偏 halfThickness
            Vector3 v0 = a - offset;
            Vector3 v1 = a + offset;
            Vector3 v2 = b + offset;
            Vector3 v3 = b - offset;

            int baseIndex = vertices.Count;

            vertices.Add(v0);
            vertices.Add(v1);
            vertices.Add(v2);
            vertices.Add(v3);

            // === 新增：為這條 segment 決定顏色（越新的越亮） ===
            if (useVertexColor)
            {
                float t = (segmentCount <= 1) ? 1f : (i / (float)(segmentCount - 1)); // 0=最舊,1=最新
                Color c;

                if (colorOverAge != null)
                {
                    // Gradient 優先（可做色相變化）
                    c = colorOverAge.Evaluate(t);
                }
                else
                {
                    float tt = Mathf.Pow(t, powGamma);
                    // 亮度倍率（最舊->最新）
                    float intensity = Mathf.Lerp(oldestIntensity, newestIntensity, tt);
                    c = baseColor * intensity;
                    float alphaIntensity = Mathf.Lerp(oldestAlpha, newestAlpha, t);
                    c.a = alphaIntensity;
                    // c.a = 1f;
                    
                }

                colors.Add(c);
                colors.Add(c);
                colors.Add(c);
                colors.Add(c);
            }

            indices.Add(baseIndex + 0);
            indices.Add(baseIndex + 1);
            indices.Add(baseIndex + 2);

            indices.Add(baseIndex + 2);
            indices.Add(baseIndex + 3);
            indices.Add(baseIndex + 0);
        }

        lineMesh.SetVertices(vertices);
        lineMesh.SetTriangles(indices, 0);

        if (useVertexColor)
        {
            lineMesh.SetColors(colors);
        }

        if (recalcBoundsEveryRebuild)
        {
            lineMesh.RecalculateBounds();
        }
        else
        {
            lineMesh.bounds = fixedBounds;
        }
    }

    #endregion

    public float GetTimeInterval()
    {
        return sampleInterval;
    }
}
