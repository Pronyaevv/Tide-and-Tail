using UnityEngine;

public class CameraFollow : MonoBehaviour
{
    [Header("За кем следим")]
    [SerializeField] private Transform target;

    [Header("Плавность")]
    [SerializeField] private float smoothSpeed = 8f;
    [SerializeField] private Vector3 offset = new Vector3(0f, 0f, -10f);

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 desiredPosition = target.position + offset;
        transform.position = Vector3.Lerp(transform.position, desiredPosition, smoothSpeed * Time.deltaTime);
    }
}