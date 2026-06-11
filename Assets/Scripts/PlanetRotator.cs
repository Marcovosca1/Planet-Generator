using UnityEngine;

public class PlanetRotator : MonoBehaviour
{
    [Tooltip("Degrees per second.")]
    public float speed = 10f;
    public Vector3 axis = Vector3.up;

    void Update()
    {
        transform.Rotate(axis.normalized, speed * Time.deltaTime, Space.Self);
    }
}
