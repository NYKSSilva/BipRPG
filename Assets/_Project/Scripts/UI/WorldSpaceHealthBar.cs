using UnityEngine;

public class WorldSpaceHealthBar : MonoBehaviour
{
    [Header("Referências")]
    public Canvas canvas;
    public Camera targetCamera;

    private void Awake()
    {
        if (canvas == null)
            canvas = GetComponent<Canvas>();
        if (targetCamera == null)
            targetCamera = Camera.main;
        if (canvas != null)
            canvas.worldCamera = targetCamera;
    }

    private void LateUpdate()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;
        if (targetCamera == null)
            return;
        if (canvas != null && canvas.worldCamera != targetCamera)
            canvas.worldCamera = targetCamera;

        Vector3 towardCamera = targetCamera.transform.position - transform.position;
        if (towardCamera.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(towardCamera, Vector3.up);
    }
}
