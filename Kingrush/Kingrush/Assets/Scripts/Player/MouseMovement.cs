using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;


public class MouseMovement : MonoBehaviour
{
    [Header("Mouse Settings")]
    public float mouseSensitivity = 0.11f;
    public float minPitch = -35f;
    public float maxPitch = 70f;

    [Header("Player Body")]
    public Transform playerBody;
    public float distance = 4f;

    [Header("Zoom Settings")]
    public float minDistance = 1.5f;
    public float maxDistance = 10f;
    public float zoomSpeed = 0.75f;
    public float zoomSmoothTime = 0.1f;

    private InputSystem_Actions inputSystem;
    private float pitch = 15f;
    private float targetDistance;
    private float zoomVelocity;

    private void Awake()
    {
        inputSystem = new InputSystem_Actions();
        Cursor.lockState = CursorLockMode.Locked;
        distance = Mathf.Clamp(distance, minDistance, maxDistance);
        targetDistance = distance;
    }

    private void OnValidate()
    {
        minDistance = Mathf.Max(0.5f, minDistance);
        maxDistance = Mathf.Max(minDistance, maxDistance);
        distance = Mathf.Clamp(distance, minDistance, maxDistance);
        zoomSmoothTime = Mathf.Max(0f, zoomSmoothTime);
    }

    void Update()
    {
        if (playerBody == null) return;

        Vector2 mouseLook = inputSystem.Player.Look.ReadValue<Vector2>();
        float mouseX = mouseLook.x * mouseSensitivity;
        float mouseY = mouseLook.y * mouseSensitivity;

        playerBody.Rotate(Vector3.up * mouseX);

        pitch -= mouseY;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        float scrollY = inputSystem.UI.ScrollWheel.ReadValue<Vector2>().y;
        if (Mathf.Abs(scrollY) > 0.01f)
        {
            targetDistance = Mathf.Clamp(targetDistance - scrollY * zoomSpeed, minDistance, maxDistance);
        }

        distance = zoomSmoothTime > 0f
            ? Mathf.SmoothDamp(distance, targetDistance, ref zoomVelocity, zoomSmoothTime)
            : targetDistance;

        Quaternion pitchRotation = Quaternion.Euler(pitch, 0f, 0f);
        transform.localPosition = pitchRotation * new Vector3(0f, 0f, -distance);
        transform.localRotation = pitchRotation;
    }



    private void OnEnable()
    {
        inputSystem.Enable();
    }

    private void OnDisable()
    {
        inputSystem.Disable();
    }
}
