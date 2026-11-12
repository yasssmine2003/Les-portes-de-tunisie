using UnityEngine;

// Fait tourner le cube en continu sur plusieurs axes,
// avec un léger effet de "respiration" (échelle) et de flottement.
public class RotatingCube : MonoBehaviour
{
    [Header("Rotation (degrés par seconde)")]
    public Vector3 rotationSpeed = new Vector3(30f, 60f, 15f);

    [Header("Flottement")]
    public bool bob = true;
    public float bobHeight = 0.25f;
    public float bobSpeed = 2f;

    private Vector3 startPos;

    void Start()
    {
        startPos = transform.position;
    }

    void Update()
    {
        transform.Rotate(rotationSpeed * Time.deltaTime, Space.Self);

        if (bob)
        {
            float y = Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            transform.position = startPos + new Vector3(0f, y, 0f);
        }
    }
}
