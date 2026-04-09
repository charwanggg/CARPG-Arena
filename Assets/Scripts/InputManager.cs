using UnityEngine;
using UnityEngine.InputSystem;
using System;

public class InputManager : MonoBehaviour
{
    private PlayerInput input;

    // Public events (VERY important for clean architecture)
    public static event Action OnMouseDown;
    public static event Action OnMouseUp;
    public static event Action<Vector2> OnMouseMove;
    private Vector2 MousePos;

    void Awake()
    {
        input = new PlayerInput();

        // Mouse Down
        input.Player.Click.started += _ =>
        {
            Debug.Log("CLICKED");
            OnMouseDown?.Invoke();
        };

        // Mouse Up
        input.Player.Click.canceled += _ =>
        {
            OnMouseUp?.Invoke();
        };

        // Mouse Move
        input.Player.Point.performed += ctx =>
        {
            Vector2 pos = ctx.ReadValue<Vector2>();
            MousePos = pos;
            OnMouseMove?.Invoke(pos);
        };
    }

    void OnEnable()
    {
        input.Enable();
    }

    void OnDisable()
    {
        input.Disable();
    }
}