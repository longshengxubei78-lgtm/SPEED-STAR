using UnityEngine;
public class CPUDrivingController
{
    private Transform _carTransform;
    private RaycastHit _hitInfo;
    private CPUData _cpuData;
    private WayPointNode _currentWayPoint;
    private LayerMask _wallLayer;
    private Rigidbody _rigidbody;
    private float _driveForce;

    public CPUDrivingController(Transform carTransform, Rigidbody rigidbody, CarMoveParameters moveParameters,
                                CPUData cpuData, WayPointNode firstWayPoint, LayerMask wallLayer)
    {
        _carTransform = carTransform;
        _rigidbody = rigidbody;
        _driveForce = moveParameters.DriveForce;
        _cpuData = cpuData;
        _currentWayPoint = firstWayPoint;
        _wallLayer = wallLayer;
    }
    public InputInfo GetInputInfo()
    {
        // CPUの入力を生成するロジックをここに実装する
        // 例えば、ランダムな入力や特定のパターンに基づく入力など
        _currentWayPoint = TryGetNextWayPoint();

        float horizontal = GetHorizontalInput(_currentWayPoint);
        float vertical = GetVerticalInput();
        bool isDrifted = GetDriftInput();
        return new InputInfo(horizontal, vertical, isDrifted);
    }
    private WayPointNode TryGetNextWayPoint()
    {
        Vector3 carPosition = _carTransform.position;
        carPosition.y = 0f;

        Vector3 wayPointPosition = _currentWayPoint.transform.position;
        wayPointPosition.y = 0f;

        float distanceToNextWayPoint = Vector3.Distance(carPosition, wayPointPosition);
        if (distanceToNextWayPoint < 20f)
        {
            return _currentWayPoint.GetNextWaypoint();
        }
        return _currentWayPoint;
    }
    private float GetHorizontalInput(WayPointNode wayPoint)
    {
        float wallAvoidanceInput = SearchWall();


        Vector3 direction =
            wayPoint.transform.position - _carTransform.position;

        float angle = Vector3.SignedAngle(
            _carTransform.forward,
            direction,
            _carTransform.up);

        float horizontalInput = angle /  _cpuData.MaxSteeringAngle;
        horizontalInput += wallAvoidanceInput * _cpuData.WallAvoidWeight;
        horizontalInput = Mathf.Clamp(horizontalInput, -1f, 1f);

        Debug.Log($"Angle: {angle:F2}, Input: {horizontalInput:F2}");
        return horizontalInput;
    }
    private const float MinBrakeSpeed = 1f;  // これ未満ではブレーキしない(後退防止)
    private const float CoastRatio = 0.7f;   // 停止距離が余裕の7割を超えたらアクセルを離す

    private float GetVerticalInput()
    {
        Vector3 origin = _carTransform.position + _carTransform.up * _cpuData.WallOriginHeight;

        bool isHit = Physics.Raycast(origin, _carTransform.forward, out _hitInfo,
                                     _cpuData.ForwardSearchDistance, _wallLayer);
        if (!isHit)
        {
            return 1f; // 前方に壁がない → 全開
        }

        // 前方へ進む速さ
        float speed = Vector3.Dot(_rigidbody.linearVelocity, _carTransform.forward);
        if (speed < MinBrakeSpeed)
        {
            return 1f; // ほぼ止まっているときに -1 を返すと後退してしまう
        }

        // 自車が出せる減速度(力 ÷ 質量)。坂や高速域の減力を効率でならす
        float deceleration = _driveForce / _rigidbody.mass * _cpuData.BrakeEfficiency;
        float brakingDistance = speed * speed / (2f * deceleration);

        float remaining = _hitInfo.distance - _cpuData.BrakeMargin;

        if (brakingDistance >= remaining)
        {
            return -1f; // 間に合わない → ブレーキ
        }
        if (brakingDistance >= remaining * CoastRatio)
        {
            return 0f;  // ギリギリ → アクセルを離す
        }
        return 1f;
    }
    private bool GetDriftInput()
    {
        // CPUのドリフト入力を生成するロジックをここに実装する
        // 例えば、ランダムな値や特定の条件に基づく値など
        return false;
    }
    private float SearchWall()
    {
        Vector3 center =
            _carTransform.position +
            _carTransform.up * _cpuData.WallOriginHeight;

        Vector3 side = _carTransform.right * _cpuData.WallSideOffset;

        bool isRightHit = Physics.BoxCast(
            center + side,
            _cpuData.WallBoxHalfExtents,
            _carTransform.forward,
            out RaycastHit rightHit,
            _carTransform.rotation,
            _cpuData.WallSearchDistance,
            _wallLayer
        );

        bool isLeftHit = Physics.BoxCast(
            center - side,
            _cpuData.WallBoxHalfExtents,
            _carTransform.forward,
            out RaycastHit leftHit,
            _carTransform.rotation,
            _cpuData.WallSearchDistance,
            _wallLayer
        );

        float rightDistance = _cpuData.WallSearchDistance;
        float leftDistance = _cpuData.WallSearchDistance;

        if (isRightHit)
        {
            rightDistance = rightHit.distance;
        }

        if (isLeftHit)
        {
            leftDistance = leftHit.distance;
        }

        float rightDanger = 1f -
            Mathf.Clamp01(rightDistance / _cpuData.WallSearchDistance);

        float leftDanger = 1f -
            Mathf.Clamp01(leftDistance / _cpuData.WallSearchDistance);

        return leftDanger - rightDanger;
    }

}