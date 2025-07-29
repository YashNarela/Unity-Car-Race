using UnityEngine;

public class CarCameraFollow : MonoBehaviour
{
    public Transform target; // Your car
    public Vector3 offset = new Vector3(0, 5f, -10f); // Position: above and behind
    public float followSpeed = 10f;
    public float rotationSpeed = 5f;

    void LateUpdate()
    {
        if (target == null) return;

        // Calculate desired position (relative to car's local rotation)
        Vector3 desiredPosition = target.position + target.rotation * offset;

        // Smooth position
        transform.position = Vector3.Lerp(transform.position, desiredPosition, followSpeed * Time.deltaTime);

        // Smooth rotation to always look at the car
        Quaternion desiredRotation = Quaternion.LookRotation(target.position - transform.position);
        transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation, rotationSpeed * Time.deltaTime);
    }
}
