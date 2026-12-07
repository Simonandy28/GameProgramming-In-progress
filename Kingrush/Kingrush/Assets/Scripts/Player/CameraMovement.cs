using UnityEngine;

public class CameraMovement : MonoBehaviour
{
    [Header("References")]
    public Transform playerBody;
    public Transform cameraPivot;


    private void LateUpdate()
    {
       if (cameraPivot == null) return;

        transform.position = cameraPivot.position;

        if (playerBody != null)
        {
            transform.rotation = Quaternion.Euler(0f, playerBody.eulerAngles.y, 0f);
        }
    }
}
