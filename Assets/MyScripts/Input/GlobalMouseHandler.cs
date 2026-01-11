using UnityEngine;
using UnityEngine.InputSystem;

public class GlobalMouseHandler : MonoBehaviour
{
    public BinarySystemManager manager;

    public Camera mainCamera;

    public UIController uIController;

    public float rotationSpeed = 0.2f;

    private Vector2 lastMousePosition;
    private bool isRightMouseDown = false;

    // Update is called once per frame
    void Update()
    {
        if (Mouse.current.leftButton.wasPressedThisFrame)
        {
            HandleMouseLeftClick();
        }

        // 檢查右鍵是否被按下，並開始旋轉
        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            HandleRightMousePress();
        }
        // 檢查右鍵是否被釋放，並停止旋轉
        if (Mouse.current.rightButton.wasReleasedThisFrame)
        {
            HandleRightMouseRelease();
        }
        // 如果右鍵按下並且有鼠標移動，則處理視角旋轉
        if (isRightMouseDown)
        {
            RotateCameraWithMouse();
        }
    }

    private void HandleMouseLeftClick()
    {
        if (uIController != null && uIController.isControllerBordOpen) return;
        if (manager == null) return;

        Ray ray = mainCamera.ScreenPointToRay(Mouse.current.position.ReadValue());
        RaycastHit hit;

        if (!Physics.Raycast(ray, out hit))
        {
            manager.MoveCurrentByMousePosition(mainCamera.transform.position, ray);
        }
    }

    private void HandleRightMousePress()
    {
        // if (uIController != null && uIController.isControllerBordOpen) return;
        // if (manager == null) return;

        // 當右鍵按下時，記錄下當前鼠標的位置
        lastMousePosition = Mouse.current.position.ReadValue();
        isRightMouseDown = true;
    }

    private void HandleRightMouseRelease()
    {
        isRightMouseDown = false;
    }

    private void RotateCameraWithMouse()
    {
        // 取得當前鼠標位置
        Vector2 currentMousePosition = Mouse.current.position.ReadValue();

        // 計算鼠標移動的距離
        Vector2 deltaMouse = currentMousePosition - lastMousePosition;

        // 轉動相機，根據鼠標的移動來更新相機的旋轉
        float horizontalRotation = deltaMouse.x * rotationSpeed;
        float verticalRotation = -deltaMouse.y * rotationSpeed;

        // 更新相機的旋轉（這裡假設你想改變相機的視角）
        mainCamera.transform.Rotate(Vector3.up, horizontalRotation, Space.World);
        mainCamera.transform.Rotate(Vector3.right, verticalRotation, Space.Self);

        // 限制相機的垂直旋轉，避免過度旋轉
        // Vector3 currentRotation = mainCamera.transform.rotation.eulerAngles;
        // currentRotation.x = Mathf.Clamp(currentRotation.x, -80f, 80f);  // 限制垂直旋轉角度
        // mainCamera.transform.rotation = Quaternion.Euler(currentRotation);

        // 更新上次的鼠標位置
        lastMousePosition = currentMousePosition;
    }
}
