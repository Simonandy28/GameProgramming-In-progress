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
  
    private InputSystem_Actions inputSystem;    
    private float pitch = 15f;


    private void Awake()
    {    
        inputSystem = new InputSystem_Actions();
        Cursor.lockState = CursorLockMode.Locked;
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
