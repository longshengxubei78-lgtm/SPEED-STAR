using UnityEngine;

public sealed class CameraTargetFollower
{
    private const float SteeringOffset = 0.48f;
    private const float DriftOffset = 0.84f;
    private const float HeadingResponse = 12f;
    private const float OffsetResponse = 8f;

    private readonly Rigidbody _body;
    private readonly Transform _car;
    private readonly Transform _target;
    private float _sideOffset;

    public CameraTargetFollower(Rigidbody playerRigidbody, Transform cameraTransform)
    {
        _body = playerRigidbody;
        _car = playerRigidbody.transform;
        _target = cameraTransform;
    }

    public void SnapToCar()
    {
        _sideOffset = 0f;
        _target.SetPositionAndRotation(_car.position, Quaternion.LookRotation(FlatForward()));
    }

    public void Follow(float steering, CarState state, float deltaTime)
    {
        Vector3 velocity = Vector3.ProjectOnPlane(_body.linearVelocity, Vector3.up);
        float speed = velocity.magnitude;
        Vector3 forward = FlatForward();
        Vector3 travel = velocity.normalized;

        // 低速と後退では車の正面を維持し、高速では進行方向へ視線を寄せる。
        float moving = Mathf.InverseLerp(3f, 13f, speed);
        float alignment = Mathf.InverseLerp(0f, 0.55f, Vector3.Dot(forward, travel));
        float weight = state == CarState.Drift ? 0.85f : 0.65f;
        Vector3 heading = Vector3.Slerp(forward, travel, moving * alignment * weight);
        if (state == CarState.Air)
        {
            // 空中で車体が回転しても、カメラは水平を保つ。
            heading = speed > 3f ? travel : _target.forward;
        }

        Quaternion rotation = Quaternion.Slerp(_target.rotation, Quaternion.LookRotation(heading),
            1f - Mathf.Exp(-HeadingResponse * deltaTime));

        // 前後は車に固定する。旋回時の横移動だけを滑らかにする。
        float width = state == CarState.Drift ? DriftOffset : SteeringOffset;
        float offset = state == CarState.Air ? 0f : steering * width * moving;
        _sideOffset = Mathf.Lerp(_sideOffset, offset, 1f - Mathf.Exp(-OffsetResponse * deltaTime));
        _target.SetPositionAndRotation(_car.position + rotation * Vector3.right * _sideOffset, rotation);
    }

    private Vector3 FlatForward()
    {
        Vector3 forward = Vector3.ProjectOnPlane(_car.forward, Vector3.up);
        return forward.sqrMagnitude > 0.0001f ? forward.normalized : Vector3.forward;
    }
}
