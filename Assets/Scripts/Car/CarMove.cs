using UnityEngine;

public class CarMove
{
    // ===== 参照 =====
    private readonly Rigidbody _rigidbody;
    private readonly Transform _transform;
    private readonly SlopeDriveForceModifier _uphillDeceleration;



    // ===== 走行パラメータ =====
    private readonly CarMoveParameters _parameters;

    private Vector3 _groundNormal = Vector3.up;


    public CarMove(Rigidbody rb, Transform myTransform, CarMoveParameters parameters)
    {
        _rigidbody = rb;
        _transform = myTransform;
        _parameters = parameters;

        _uphillDeceleration = new SlopeDriveForceModifier();
    }



    // 通常走行
    public void DriveUpdate(InputInfo input, GroundInfo groundInfo, float driveMultiplier = 1f)
    {
        CheckGround(groundInfo.groundNormal);
        Accelerate(input.vertical > 0f ? input.vertical * driveMultiplier : input.vertical);
        if (input.vertical != 0 || input.horizontal != 0)
        {
            Turn(input.horizontal, 1f);
        }
        LimitHorizontalSpeed(_rigidbody.linearVelocity);
        ReduceSidewaysVelocity(_rigidbody.linearVelocity);

        ApplyDeceleration();
    }

    // ドリフト走行
    public void DriftUpdate(InputInfo input, GroundInfo groundInfo)
    {
        CheckGround(groundInfo.groundNormal);
        ApplyDriftDeceleration();
        Accelerate(input.vertical);
        if (input.vertical != 0 || input.horizontal != 0)
        {
            Turn(input.horizontal, Mathf.Abs(input.horizontal) * _parameters.DriftTurnMultiplier);
        }
        LimitHorizontalSpeed(_rigidbody.linearVelocity);
        ReduceSidewaysVelocity(_rigidbody.linearVelocity);
     
        ApplyDeceleration();
    }

    private void CheckGround(Vector3 targetNormal)
    {
        _groundNormal = Vector3.Slerp(_groundNormal, targetNormal, 0.2f);
    }

    public static float GetDriveForce(CarMoveParameters parameters, float speed)
    {
        // 速度が上がるほど加速を弱める
        return speed / parameters.MaxSpeed > 0.5f ? parameters.DriveForce * 0.7f : parameters.DriveForce;
    }

    private void Accelerate(float input)
    {
        float force = _uphillDeceleration.CalculateDecelerationRate(_transform)
            * GetDriveForce(_parameters, _rigidbody.linearVelocity.magnitude) * input;

        Vector3 direction = Vector3.ProjectOnPlane(_transform.forward, _groundNormal).normalized;
        _rigidbody.AddForce(direction * force);
    }

    private void Turn(float horizontal, float multiplier)
    {
        // 低速時は旋回しない
        if (_rigidbody.linearVelocity.magnitude <= _parameters.MinTurnSpeed)
        {
            return;
        }

        float angle = horizontal * _parameters.TurnSpeed * Time.fixedDeltaTime * multiplier;
        _rigidbody.MoveRotation(_rigidbody.rotation * Quaternion.Euler(0f, angle, 0f));
    }

    /// <summary>
    /// ドリフト減速
    /// </summary>
    private void ApplyDriftDeceleration()
    {
        Vector3 v = _rigidbody.linearVelocity;
        Vector3 horizontal = new Vector3(v.x, 0f, v.z) * _parameters.DriftVelocityKeepRate;
        _rigidbody.linearVelocity = new Vector3(horizontal.x, v.y, horizontal.z);
    }

    /// <summary>
    /// 速度制限(水平のみ)
    /// </summary>
    private void LimitHorizontalSpeed(Vector3 linearVelocity)
    {
        Vector3 horizontal = Vector3.ClampMagnitude(new Vector3(linearVelocity.x, 0f, linearVelocity.z), _parameters.MaxSpeed);
        _rigidbody.linearVelocity = new Vector3(horizontal.x, linearVelocity.y, horizontal.z);
    }


    /// <summary>
    /// 横滑り抑制
    /// </summary>
    private void ReduceSidewaysVelocity(Vector3 linearVelocity)
    {
        Vector3 right = Vector3.ProjectOnPlane(_transform.right, _groundNormal).normalized;
        float sidewaysSpeed = Vector3.Dot(linearVelocity, right);

        float keep = Mathf.Pow(_parameters.SidewaysVelocityKeepRate, Time.fixedDeltaTime * 60f);
        _rigidbody.linearVelocity = linearVelocity - right * sidewaysSpeed * (1f - keep);
    }

    private void ApplyDeceleration()
    {
        float deceleration = _parameters.DecelerationRate;
        _rigidbody.AddForce(-_rigidbody.linearVelocity * deceleration, ForceMode.Acceleration);
    }
}
