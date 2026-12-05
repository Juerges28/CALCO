using UnityEngine;

public class Compass : MonoBehaviour
{
    public RectTransform needle;
    public float angleOffset = 0f;

    Transform cameraTransform;

    void LateUpdate()
    {
        if (cameraTransform == null)
        {
            if (Camera.main == null) return;
            cameraTransform = Camera.main.transform;
        }

        needle.localEulerAngles = new Vector3(0, 0, cameraTransform.eulerAngles.y + angleOffset);
    }
}
