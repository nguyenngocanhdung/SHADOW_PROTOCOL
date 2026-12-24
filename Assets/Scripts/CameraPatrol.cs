
using UnityEngine;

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
    private float waitTimer = 0f;

    private CameraDetection cameraDetection;

    private bool wasTracking = false;
    private bool returningToBase = false;

    void Start()
    {
        startAngle = transform.eulerAngles.z;
        targetAngle = startAngle + patrolAngle;

        cameraDetection = GetComponent<CameraDetection>();

        if (cameraDetection == null)
        {
            Debug.LogError(
                "CameraPatrol can CameraDetection tren cung GameObject!"
            );

            enabled = false;
        }
    }

    void Update()
    {
        if (cameraDetection == null)
            return;

        if (cameraDetection.isDisabled)
            return;

        Transform player = cameraDetection.DetectedPlayer;

        // =================================
        // CAMERA DANG PHAT HIEN PLAYER
        // =================================

        if (player != null)
        {
            wasTracking = true;
            returningToBase = false;

            Vector2 direction =
                (Vector2)player.position -
                (Vector2)transform.position;

            if (direction.sqrMagnitude > 0.001f)
            {
                float desiredAngle =
                    Mathf.Atan2(
                        direction.y,
                        direction.x
                    ) * Mathf.Rad2Deg - 90f;

                float currentAngle =
                    transform.eulerAngles.z;

                float newAngle =
                    Mathf.MoveTowardsAngle(
                        currentAngle,
                        desiredAngle,
                        trackingSpeed * Time.deltaTime
                    );

                transform.rotation =
                    Quaternion.Euler(0f, 0f, newAngle);
            }

            return;
        }

        // =================================
        // MAT DAU PLAYER
        // =================================

        if (wasTracking)
        {
            wasTracking = false;
            returningToBase = true;
            waitTimer = 0f;
        }

        // Quay ve huong ban dau
        if (returningToBase)
        {
            float currentAngle =
                transform.eulerAngles.z;

            float newAngle =
                Mathf.MoveTowardsAngle(
                    currentAngle,
                    startAngle,
                    returnSpeed * Time.deltaTime
                );

            transform.rotation =
                Quaternion.Euler(0f, 0f, newAngle);

            if (Mathf.Abs(
                Mathf.DeltaAngle(newAngle, startAngle)
            ) < 0.2f)
            {
                transform.rotation =
                    Quaternion.Euler(0f, 0f, startAngle);

                returningToBase = false;
                rotatingRight = true;
                targetAngle = startAngle + patrolAngle;
            }

            return;
        }

        // =================================
        // PATROL BINH THUONG
        // =================================

        if (waitTimer > 0f)
        {
            waitTimer -= Time.deltaTime;
            return;
        }

        float patrolCurrentAngle =
            transform.eulerAngles.z;

        float patrolNewAngle =
            Mathf.MoveTowardsAngle(
                patrolCurrentAngle,
                targetAngle,
                rotationSpeed * Time.deltaTime
            );

        transform.rotation =
            Quaternion.Euler(0f, 0f, patrolNewAngle);

        if (Mathf.Abs(
            Mathf.DeltaAngle(patrolNewAngle, targetAngle)
        ) < 0.1f)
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
