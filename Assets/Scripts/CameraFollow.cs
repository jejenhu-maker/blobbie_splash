using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    public BlobbieGrowth growth;

    [Header("Offset")]
    public Vector3 baseOffset = new Vector3(0f, 5f, -8f);

    [Tooltip("How much extra distance per unit of size above 1.")]
    public float sizeZoomFactor = 1.2f;

    [Header("Smoothing")]
    public float positionLerp = 5f;
    public float rotationLerp = 5f;

    void LateUpdate()
    {
        if (target == null) return;

        float size = growth != null ? growth.CurrentSize : 1f;
        float zoom = 1f + sizeZoomFactor * Mathf.Max(0f, size - 1f);
        Vector3 desired = target.position + baseOffset * zoom;

        transform.position = Vector3.Lerp(transform.position, desired, Time.deltaTime * positionLerp);

        Quaternion lookRot = Quaternion.LookRotation(target.position + Vector3.up * 1.5f * zoom - transform.position, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, lookRot, Time.deltaTime * rotationLerp);
    }
}
