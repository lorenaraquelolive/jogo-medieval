using UnityEngine;

public class RotatingProp : MonoBehaviour
{
    [SerializeField] private Vector3 rotationSpeed = new Vector3(0f, 90f, 0f);
    [SerializeField] private float bobAmplitude = 0.15f;
    [SerializeField] private float bobFrequency = 2f;

    private Vector3 startPosition;

    private void Start()
    {
        startPosition = transform.localPosition;
    }

    private void Update()
    {
        transform.Rotate(rotationSpeed * Time.deltaTime);

        if (bobAmplitude > 0f)
        {
            float offsetY = Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
            transform.localPosition = startPosition + new Vector3(0f, offsetY, 0f);
        }
    }
}
