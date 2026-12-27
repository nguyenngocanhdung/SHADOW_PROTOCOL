
using UnityEngine;

[RequireComponent(typeof(CameraDetection))]
public class CameraPatrol : MonoBehaviour
{
    [Header("Patrol Settings")]
    public float patrolAngle = 45f;
    public float rotationSpeed = 45f;
    public float waitTime = 1.5f;

    [Header("Tracking Settings")]
    public float trackingSpeed = 120f;
    public float returnSpeed = 60f;

    private float startAngle;
    private float targetAngle;

    private bool rotatingRight = true;
    private float waitTimer;

    private CameraDetection cameraDetection;

    private bool wasTracking;
    private bool returningToBase;

    void Start()
    {
        startAngle = transform.eulerAngles.z;
        targetAngle = startAngle + patrolAngle;

        cameraDetection = GetComponent<CameraDetection>();

        if (cameraDetection == null)
        {
            Debug.LogError("CameraPatrol: Khong tim thay CameraDetection!");
            enabled = false;
        }
    }

    void Update()
    {
        if (cameraDetection == null || cameraDetection.isDisabled)
            return;

        Transform player = cameraDetection.DetectedPlayer;

        // Phat hien Player: quay theo Player
        if (player != null)
        {
            wasTracking = true;
            returningToBase = false;

            Vector2 direction =
                (Vector2)player.position - (Vector2)transform.position;

            if (direction.sqrMagnitude > 0.001f)
            {
                float desiredAngle =
                    Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f;

                float newAngle = Mathf.MoveTowardsAngle(
                    transform.eulerAngles.z,
                    desiredAngle,
                    trackingSpeed * Time.deltaTime
                );

                transform.rotation = Quaternion.Euler(0f, 0f, newAngle);
            }

            return;
        }

        // Player bien mat
        if (wasTracking)
        {
            wasTracking = false;
            returningToBase = true;
            waitTimer = 0f;
        }

        // Quay ve huong ban dau
        if (returningToBase)
        {
            float newAngle = Mathf.MoveTowardsAngle(
                transform.eulerAngles.z,
                startAngle,
                returnSpeed * Time.deltaTime
            );

            transform.rotation = Quaternion.Euler(0f, 0f, newAngle);

            if (Mathf.Abs(Mathf.DeltaAngle(newAngle, startAngle)) < 0.2f)
            {
                transform.rotation = Quaternion.Euler(0f, 0f, startAngle);

                returningToBase = false;
                rotatingRight = true;
                targetAngle = startAngle + patrolAngle;
            }

            return;
        }

        // Cho camera dung tai hai dau goc quet
        if (waitTimer > 0f)
        {
            waitTimer -= Time.deltaTime;
            return;
        }

        // Quet qua lai
        float patrolNewAngle = Mathf.MoveTowardsAngle(
            transform.eulerAngles.z,
            targetAngle,
            rotationSpeed * Time.deltaTime
        );

        transform.rotation = Quaternion.Euler(0f, 0f, patrolNewAngle);

        if (Mathf.Abs(Mathf.DeltaAngle(patrolNewAngle, targetAngle)) < 0.1f)
        {
            rotatingRight = !rotatingRight;

            targetAngle = rotatingRight
                ? startAngle + patrolAngle
                : startAngle - patrolAngle;

            waitTimer = waitTime;
        }
    }

    public void ResetPatrol()
    {
        startAngle = transform.eulerAngles.z;
        targetAngle = startAngle + patrolAngle;

        rotatingRight = true;
        waitTimer = 0f;

        wasTracking = false;
        returningToBase = false;
    }
}
