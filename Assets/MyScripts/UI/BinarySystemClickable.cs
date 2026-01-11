using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 掛在「雙星 root」上的可點擊元件：
/// - 需要 Collider 才能被滑鼠 Raycast 到
/// - OnMouseDown 時呼叫 BinarySystemManager，請它把自己設為 current
/// </summary>
[RequireComponent(typeof(BinarySystemCollider))]  // 確保每個雙星有 Collider
public class BinarySystemClickable : MonoBehaviour
{
    private BinarySystemManager manager;

    public void Init(BinarySystemManager mgr)
    {
        manager = mgr;
    }

    private void Update()
    {
        if (Mouse.current.leftButton.wasReleasedThisFrame)
        {
            HandleMouseLeftClick();
        }
    }

    private void HandleMouseLeftClick()
    {
        // 產生一個射線從螢幕點擊位置發射出去
        Ray ray = Camera.main.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit hit;

        if (Physics.Raycast(ray, out hit))
        {
            // 如果射線碰到某個物體
            Debug.Log("射線命中物體：" + hit.transform.name);
            // is Hit itself
            if(hit.transform.name != gameObject.name) return;
            manager.SelectSystemByRoot(gameObject);
        }
    }
}

