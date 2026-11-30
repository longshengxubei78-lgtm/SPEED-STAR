using UnityEngine;
public class CPUDrivingController
{
    private Transform _carTransform;
    private RaycastHit _hitInfo;
    private CPUData _cpuData;
    private WayPointsSetting _currentWayPoint;
    private LayerMask _wallLayer;
    public CPUDrivingController(Transform carTransform, CPUData cpuData, WayPointsSetting firstWayPoint, LayerMask wallLayer)
    {
        _carTransform = carTransform;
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
    private WayPointsSetting TryGetNextWayPoint()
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
    private float GetHorizontalInput(WayPointsSetting wayPoint)
    {
        float wallAvoidanceInput = SearchWall();


        Vector3 direction =
            wayPoint.transform.position - _carTransform.position;

        float angle = Vector3.SignedAngle(
            _carTransform.forward,
            direction,
            _carTransform.up);

        float horizontalInput = angle /  _cpuData.MaxSteeringAngle;

        horizontalInput = Mathf.Clamp(horizontalInput, -1f, 1f);

        Debug.Log($"Angle: {angle:F2}, Input: {horizontalInput:F2}");
        return horizontalInput;
    }
    private float GetVerticalInput()
    {
        Physics.Raycast(_carTransform.position, _carTransform.forward, out _hitInfo);

        float distance = _hitInfo.distance;
        if(distance < _cpuData.AccelerationDistance)
        {
            return 1f; // 前方に障害物が近い場合は加速
        }
        else if (distance < _cpuData.DecelerationDistance)
        {
            return 0.5f; // 前方に障害物がある場合は減速
        }
        else
        {
            return 1f; // 前方に障害物がない場合は通常速度
        }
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
        else
        {
            rightDistance = 0f;
        }
        if (isLeftHit)
        {
            leftDistance = leftHit.distance;
        }
        else
        {
            leftDistance = 0f;
        }

        float rightDanger = 1f -
            Mathf.Clamp01(rightDistance / _cpuData.WallSearchDistance);

        float leftDanger = 1f -
            Mathf.Clamp01(leftDistance / _cpuData.WallSearchDistance);

        return leftDanger - rightDanger;
    }

}