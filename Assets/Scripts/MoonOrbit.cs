using UnityEngine;

// Attach to the Moon GameObject.
// Position is computed analytically each frame from a running angle,
// so the orbit radius never drifts regardless of framerate or run time.
public class MoonOrbit : MonoBehaviour
{
    [Tooltip("The object to orbit around (drag the Planet here).")]
    public Transform orbitTarget;

    [Tooltip("Degrees per second for the orbit.")]
    public float orbitSpeed = 8f;

    [Tooltip("Axis of the orbital plane in world space.")]
    public Vector3 orbitAxis = Vector3.up;

    [Header("Self Rotation")]
    public bool selfRotate = true;
    [Tooltip("Degrees per second for the self spin.")]
    public float selfRotateSpeed = 3f;
    public Vector3 selfRotateAxis = Vector3.up;

    float   _angle;
    float   _radius;
    float   _axisHeight;   // distance along orbitAxis — preserves initial inclination
    Vector3 _startDir;     // initial direction in the orbit plane

    void Start()
    {
        if (orbitTarget == null) return;

        Vector3 axis   = orbitAxis.normalized;
        Vector3 offset = transform.position - orbitTarget.position;

        // Component along the axis (height above orbital plane)
        _axisHeight = Vector3.Dot(offset, axis);

        // Component in the orbital plane → defines the orbit radius and start direction
        Vector3 inPlane = offset - axis * _axisHeight;
        _radius   = inPlane.magnitude;
        _startDir = _radius > 1e-5f ? inPlane.normalized : Vector3.right;

        _angle = 0f;
    }

    void Update()
    {
        if (orbitTarget == null) return;

        _angle += orbitSpeed * Time.deltaTime;

        // Exact position: no accumulated error
        Vector3 axis = orbitAxis.normalized;
        Vector3 dir  = Quaternion.AngleAxis(_angle, axis) * _startDir;
        transform.position = orbitTarget.position + dir * _radius + axis * _axisHeight;

        if (selfRotate)
            transform.Rotate(selfRotateAxis.normalized, selfRotateSpeed * Time.deltaTime, Space.Self);
    }
}
