// using UnityEngine;
//
// /// <summary>
// /// 使用 2D 圓形碰撞器來包圍整個雙星系統，包括行星和它們之間的連線。  
// /// 半徑是 X-Y 平面上的最大距離。
// /// </summary>
// [RequireComponent(typeof(CircleCollider2D))]
// public class BinarySystemCollider : MonoBehaviour
// {
//     [Header("要納入計算的行星")]
//     [SerializeField] private Transform planet1;
//     [SerializeField] private Transform planet2;
//
//     [Header("包圍裕度設定")]
//     [Tooltip("在實際最大半徑之外多留一點空間，避免線寬或視覺效果被切掉。")]
//     [SerializeField] private float radiusMargin = 0.5f;
//
//     [Tooltip("最小半徑，避免半徑太小導致很難點到。")]
//     [SerializeField] private float minRadius = 1.0f;
//
//     [Tooltip("是否將 Collider 設為 Trigger（用於點選 / 偵測射線而非物理解算）。")]
//     [SerializeField] private bool isTrigger = true;
//
//     private CircleCollider2D circleCollider;
//
//     // 「目前為止」觀察到的最大半徑（local space）
//     private float maxRadius = 0f;
//
//     public void Initialize(Transform p1, Transform p2)
//     {
//         planet1 = p1;
//         planet2 = p2;
//         // 初始重算一次
//         ResetBounds();
//         ForceUpdateBounds();
//     }
//
//     private void Awake()
//     {
//         circleCollider = GetComponent<CircleCollider2D>();
//         circleCollider.isTrigger = isTrigger;
//     }
//
//     /// <summary>
//     /// 如果你想重新開始計算（例如重置系統），可以呼叫這個。
//     /// </summary>
//     public void ResetBounds()
//     {
//         maxRadius = 0f;
//     }
//
//     private void LateUpdate()
//     {
//         UpdateBoundsIncremental();
//     }
//
//     /// <summary>
//     /// 每幀增量更新，只會讓半徑變大不會變小。
//     /// </summary>
//     private void UpdateBoundsIncremental()
//     {
//         bool changed = false;
//
//         UpdateFromTransform(planet1, ref changed);
//         UpdateFromTransform(planet2, ref changed);
//
//         if (changed)
//         {
//             ApplyToCollider();
//         }
//     }
//
//     /// <summary>
//     /// 如果你想強制當下完整掃一次（例如 Initialize 之後），可以呼叫這個。
//     /// </summary>
//     public void ForceUpdateBounds()
//     {
//         bool dummy = false;
//         maxRadius = 0f;
//
//         UpdateFromTransform(planet1, ref dummy);
//         UpdateFromTransform(planet2, ref dummy);
//
//         ApplyToCollider();
//     }
//
//     private void UpdateFromTransform(Transform t, ref bool changedFlag)
//     {
//         if (t == null) return;
//
//         // 轉成 root 的 local space
//         Vector3 local = transform.InverseTransformPoint(t.position);
//
//         // 水平半徑（X-Y 平面上的距離）
//         float horizontalRadius = new Vector2(local.x, local.y).magnitude;
//
//         if (horizontalRadius > maxRadius)
//         {
//             maxRadius = horizontalRadius;
//             changedFlag = true;
//         }
//     }
//
//     private void ApplyToCollider()
//     {
//         // 半徑加 margin
//         float radius = maxRadius + radiusMargin;
//
//         if (radius < minRadius)
//         {
//             radius = minRadius;
//         }
//
//         // 更新 CircleCollider2D 的半徑
//         circleCollider.radius = Mathf.Max(0.01f, radius);
//     }
// }

using UnityEngine;

/// <summary>
/// 動態計算一個圓筒型的 collider，包含兩顆行星和它們的連線。  
/// 半徑是 X-Y 平面上的最大距離，高度是 Z 軸上的最大高度。
/// </summary>
[RequireComponent(typeof(CapsuleCollider))]
public class BinarySystemCollider : MonoBehaviour
{
    [Header("要納入計算的行星")]
    [SerializeField] private Transform planet1;
    [SerializeField] private Transform planet2;

    [Header("包圍裕度設定")]
    [Tooltip("在實際最大半徑之外多留一點空間，避免線寬或視覺效果被切掉。")]
    [SerializeField] private float radiusMargin = 0.5f;

    [Tooltip("在實際最大高度之外多留一點空間。")]
    [SerializeField] private float heightMargin = 0.5f;

    [Tooltip("最小高度，避免高度太小導致很難點到。")]
    [SerializeField] private float minHeight = 1.0f;

    [Tooltip("是否將 Collider 設為 Trigger（用於點選 / 偵測射線而非物理解算）。")]
    [SerializeField] private bool isTrigger = true;

    private CapsuleCollider capsule;

    // 「目前為止」觀察到的最大半徑 / 高度（local space）
    private float maxRadius = 0f;
    private float maxHeight = 0f;  // 高度改為 Z 軸最大變化

    public void Initialize(Transform p1, Transform p2)
    {
        planet1 = p1;
        planet2 = p2;
        // 初始重算一次
        ResetBounds();
        ForceUpdateBounds();
    }

    private void Awake()
    {
        capsule = GetComponent<CapsuleCollider>();
        capsule.center = Vector3.zero;
        capsule.direction = 2; // 0 = X, 1 = Y, 2 = Z
        capsule.isTrigger = isTrigger;
    }

    /// <summary>
    /// 如果你想重新開始計算（例如重置系統），可以呼叫這個。
    /// </summary>
    public void ResetBounds()
    {
        maxRadius = 0f;
        maxHeight = 0f;
    }

    private void LateUpdate()
    {
        UpdateBoundsIncremental();
    }

    /// <summary>
    /// 每幀增量更新，只會讓半徑 / 高度變大不會變小。
    /// </summary>
    private void UpdateBoundsIncremental()
    {
        bool changed = false;

        UpdateFromTransform(planet1, ref changed);
        UpdateFromTransform(planet2, ref changed);

        if (changed)
        {
            ApplyToCollider();
        }
    }

    /// <summary>
    /// 如果你想強制當下完整掃一次（例如 Initialize 之後），可以呼叫這個。
    /// </summary>
    public void ForceUpdateBounds()
    {
        bool dummy = false;
        maxRadius = 0f;
        maxHeight = 0f;

        UpdateFromTransform(planet1, ref dummy);
        UpdateFromTransform(planet2, ref dummy);

        ApplyToCollider();
    }

    private void UpdateFromTransform(Transform t, ref bool changedFlag)
    {
        if (t == null) return;

        // 轉成 root 的 local space
        Vector3 local = transform.InverseTransformPoint(t.position);

        // 水平半徑（X-Y 平面上的距離）
        float horizontalRadius = new Vector2(local.x, local.y).magnitude;
        
        // 高度（Z 軸上的距離）
        float verticalHeight = Mathf.Abs(local.z);

        if (horizontalRadius > maxRadius)
        {
            maxRadius = horizontalRadius;
            changedFlag = true;
        }

        if (verticalHeight > maxHeight)
        {
            maxHeight = verticalHeight;
            changedFlag = true;
        }
    }

    private void ApplyToCollider()
    {
        // 半徑加 margin
        float radius = maxRadius + radiusMargin;

        // 高度 = maxHeight + margin（上下各一點）
        float height = maxHeight + heightMargin * 2f;

        if (height < minHeight)
        {
            height = minHeight;
        }

        // 更新 CapsuleCollider 的半徑和高度
        capsule.radius = Mathf.Max(0.01f, radius);
        capsule.height = Mathf.Max(0.01f, height);
    }
}
