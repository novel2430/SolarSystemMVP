using UnityEngine;
using UnityEngine.InputSystem;

public class GlobalKeyboardHandler : MonoBehaviour
{
    public Camera mainCamera;

    public UIController uIController;

    public float moveSpeed = 5f;

    // Update is called once per frame
    void Update()
    {
        if (Keyboard.current.wKey.IsPressed())
        {
            moveFront();
        }
        if (Keyboard.current.sKey.IsPressed())
        {
            moveBack();
        }
        if (Keyboard.current.aKey.IsPressed())
        {
            moveLeft();
        }
        if (Keyboard.current.dKey.IsPressed())
        {
            moveRight();
        }
        if (Keyboard.current.spaceKey.wasPressedThisFrame)
        {
            uIController.ToggleControllerCanvas();
        }
    }

    // 向前移動
    public void moveFront()
    {
        // 使用 Time.deltaTime 保證移動速度不受幀率影響
        mainCamera.transform.position += mainCamera.transform.forward * moveSpeed * Time.deltaTime;
        // Debug.Log($"{mainCamera.transform.position}");
    }

    // 向後移動
    public void moveBack()
    {
        mainCamera.transform.position -= mainCamera.transform.forward * moveSpeed * Time.deltaTime;
        // Debug.Log($"{mainCamera.transform.position}");
    }

    // 向左移動
    public void moveLeft()
    {
        mainCamera.transform.position -= mainCamera.transform.right * moveSpeed * Time.deltaTime;
        // Debug.Log($"{mainCamera.transform.position}");
    }

    // 向右移動
    public void moveRight()
    {
        mainCamera.transform.position += mainCamera.transform.right * moveSpeed * Time.deltaTime;
        // Debug.Log($"{mainCamera.transform.position}");
    }

}
