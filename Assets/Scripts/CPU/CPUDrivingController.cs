using UnityEngine;
public class CPUDrivingController
{
    private const int MaxLookAheadNodes = 6; // 先読みで辿るWaypointの最大数(無限ループ防止)

    private Transform _carTransform;
    private RaycastHit _hitInfo;
    private CPUData _cpuData;
    private LayerMask _wallLayer;
    private Rigidbody _rigidbody;
    private readonly CarMoveParameters _moveParameters;
    private Rigidbody _playerRigidbody = default;
    private NextWaypointSelector _selector = default;

    // カーブ判断の状態
    private float _steerAngle;
    private bool _isAngleDrifting;

    public float DriveMultiplier { get; private set; } = 1f;
    private float _paceSpeed;
    private bool _paceInitialized;
    public CPUDrivingController(Transform carTransform, Rigidbody rigidbody, CarMoveParameters moveParameters,
                                CPUData cpuData, NextWaypointSelector selector, LayerMask wallLayer, Rigidbody playerRigidBody)
    {
        _carTransform = carTransform;
        _rigidbody = rigidbody;
        _moveParameters = moveParameters;
        _cpuData = cpuData;
        _playerRigidbody = playerRigidBody;
        _selector = selector;
        _wallLayer = wallLayer;
    }
    public InputInfo GetInputInfo(float playerGap, int gridIndex)
    {
        // 自車の前方速度は一度だけ計算して各判断で使い回す
        float speed = Mathf.Max(0f, Vector3.Dot(_rigidbody.linearVelocity, _carTransform.forward));

        // 先読み点への角度(操舵・ドリフトの両方で使う)
        _steerAngle = GetSteerAngle(speed, gridIndex);

        float horizontal = GetHorizontalInput(_steerAngle, speed);
        bool isDrifted = GetDriftInput(speed, _steerAngle);
        float paceThrottle = GetPaceThrottle(playerGap, gridIndex, speed, isDrifted);
        float vertical = Mathf.Min(paceThrottle, GetWallThrottle(speed));
        return new InputInfo(horizontal, vertical, isDrifted);
    }

    // ---- カーブ判断: 速度に応じた先読み点への角度を求める ----
    private float GetSteerAngle(float speed, int gridIndex)
    {
        float lookAhead = Mathf.Max(_cpuData.CurveLookAheadMin, speed * _cpuData.CurveLookAheadTime);
        Vector3 aimPoint = GetLookAheadPoint(lookAhead, gridIndex);

        // 坂道で角度が水増しされないように、車の接地面に射影してから測る
        Vector3 direction = Vector3.ProjectOnPlane(aimPoint - _carTransform.position, _carTransform.up);
        if (direction.sqrMagnitude < 0.0001f)
        {
            return 0f;
        }

        return Vector3.SignedAngle(_carTransform.forward, direction, _carTransform.up);
    }

    // 自車から「現在のWaypoint → その次 → …」と辿った経路上で、lookAheadDistance(m)先の点を返す
    // 速いほど遠くを見るので、次のWaypointの方向へ早めに向き始める。Waypoint切り替わり時も点が飛ばない
    private Vector3 GetLookAheadPoint(float lookAheadDistance, int gridIndex)
    {
        Vector3 from = _carTransform.position;
        WayPointNode node = _selector.CurrentWayPoint;
        if (node == null) return from;
        Vector3 to = node.transform.position;
        float remaining = lookAheadDistance;

        for (int i = 0; i < MaxLookAheadNodes; i++)
        {
            float segment = Vector3.Distance(from, to);

            if (segment >= remaining && segment > 0.0001f)
            {
                return Vector3.Lerp(from, to, remaining / segment);
            }

            remaining -= segment;
            from = to;
            // 直近の進路は到達時に選び、その先はコース幅の範囲内で各車の狙いを分散する。
            WayPointNode lane = node.GetLaneNext(gridIndex);
            node = node.CenterNext;
            if (node == null || lane == null) break;
            to = Vector3.Lerp(node.transform.position, lane.transform.position, 0.55f);
        }

        return from; // 先が尽きたら最後のWaypoint
    }

    private float GetHorizontalInput(float steerAngle, float speed)
    {
        float wallAvoidanceInput = SearchWall(speed);

        // SteerFullAngle(10度)で±1。それ未満は比例させて、境目でハンドルがチラつかないようにする
        float horizontalInput = steerAngle / _cpuData.SteerFullAngle;
        horizontalInput += wallAvoidanceInput * _cpuData.WallAvoidWeight;
        horizontalInput = Mathf.Clamp(horizontalInput, -1f, 1f);

        //Debug.Log($"Angle: {steerAngle:F2}, Input: {horizontalInput:F2}");
        return horizontalInput;
    }

    // playerGapが正ならプレイヤーが前。各車の目標は前後にずらして追突を減らす。
    private float GetPaceThrottle(float playerGap, int gridIndex, float speed, bool isDrifted)
    {
        DriveMultiplier = 1f;
        if (!_cpuData.UsePaceControl || _playerRigidbody == null)
        {
            _paceInitialized = false;
            return 1f;
        }

        // 横並びで発進する先頭車は前、後列は後ろを狙う。車間は緩やかに変化させる。
        int slot = gridIndex == 0 ? -1 : gridIndex;
        float variation = 0.3f * Mathf.Sin(Time.fixedTime * 0.45f + gridIndex * 1.6f);
        float targetGap = _cpuData.PaceTargetGap + (slot + variation) * _cpuData.PaceSpacing;
        float gapError = (playerGap - targetGap) / _cpuData.PaceGapRange;
        float behind = Mathf.Clamp01(gapError);
        float ahead = Mathf.Clamp01(-gapError);

        // 同じ駆動力では全開のプレイヤーに追いつけない。実際に遅れた分だけ直線で補う。
        float straight = isDrifted ? 0f : 1f - Mathf.InverseLerp(
            _cpuData.SteerFullAngle, _cpuData.DriftAngle, Mathf.Abs(_steerAngle));
        float catchUp = Mathf.Min(behind, Mathf.Clamp01(playerGap / _cpuData.PaceGapRange));
        DriveMultiplier = Mathf.Lerp(1f, _cpuData.PaceMaxRatio, catchUp * straight);

        Vector3 velocity = _playerRigidbody.linearVelocity;
        float playerSpeed = new Vector3(velocity.x, 0f, velocity.z).magnitude;
        float cruiseSpeed = playerSpeed * Mathf.Lerp(1f, _cpuData.PaceMinRatio, ahead);
        float closingSpeed = Mathf.Max(playerSpeed, _moveParameters.MaxSpeed * 0.5f)
            * (_cpuData.PaceMaxRatio - 1f) * behind;
        float targetSpeed = Mathf.Max(_cpuData.PaceMinSpeed, cruiseSpeed) + closingSpeed;

        // 加速にはすぐ反応し、プレイヤーのミスには急減速で反応しない。
        if (!_paceInitialized)
        {
            _paceSpeed = Mathf.Max(speed, targetSpeed);
            _paceInitialized = true;
        }
        float rate = targetSpeed > _paceSpeed ? 2f : Mathf.Lerp(0.4f, 1f, ahead);
        _paceSpeed = Mathf.MoveTowards(_paceSpeed, targetSpeed,
            rate * _cpuData.PaceSpeedChangeRate * Time.fixedDeltaTime);

        // 目標速度でも走行抵抗を相殺する分は踏み続ける。先行時は惰性走行まで。
        float force = CarMove.GetDriveForce(_moveParameters, _rigidbody.linearVelocity.magnitude);
        float holdThrottle = speed * _moveParameters.DecelerationRate * _rigidbody.mass
            / Mathf.Max(1f, force * DriveMultiplier);
        float error = _paceSpeed - speed;
        float band = error >= 0f ? _cpuData.ThrottleBand : _cpuData.OverspeedBrakeBand;
        return Mathf.Clamp01(holdThrottle + error / band);
    }

    // ---- 壁による減速判断(従来ロジック。検知距離だけ速度に応じて伸ばす) ----
    private float GetWallThrottle(float speed)
    {
        if (speed < _cpuData.MinBrakeSpeed)
        {
            return 1f; // ほぼ止まっているときに -1 を返すと後退してしまう
        }

        // 自車が出せる減速度(力 ÷ 質量)。坂や高速域の減力を効率でならす
        float deceleration = _moveParameters.DriveForce / _rigidbody.mass * _cpuData.BrakeEfficiency;
        float brakingDistance = speed * speed / (2f * deceleration);

        // 速いほど遠くまで見る(制動距離+余裕より短くならない)
        float rayLength = Mathf.Max(_cpuData.ForwardSearchDistance, brakingDistance + _cpuData.BrakeMargin);

        Vector3 origin = _carTransform.position + _carTransform.up * _cpuData.WallOriginHeight;

        bool isHit = Physics.Raycast(origin, _carTransform.forward, out _hitInfo,
                                     rayLength, _wallLayer);
        if (!isHit)
        {
            return 1f; // 前方に壁がない → 全開
        }

        float remaining = _hitInfo.distance - _cpuData.BrakeMargin;

        if (brakingDistance >= remaining)
        {
            return -1f; // 間に合わない → ブレーキ
        }
        if (brakingDistance >= remaining * _cpuData.CoastRatio)
        {
            return 0f;  // ギリギリ → アクセルを離す
        }
        return 1f;
    }

    // 壁の検知距離: 低速時は従来値、速くなるほど 速度×先読み時間 まで伸ばす
    private float GetWallSearchDistance(float speed)
    {
        return Mathf.Max(_cpuData.WallSearchDistance, speed * _cpuData.WallLookAheadTime);
    }

    // ---- ドリフト判断: 「カーブがきつい(角度)」または「前方に壁」 ----
    private bool GetDriftInput(float speed, float steerAngle)
    {
        // 角度によるドリフト(開始と終了で閾値を変えて、境目のチラつきを防ぐ)
        float absAngle = Mathf.Abs(steerAngle);
        if (speed >= _cpuData.DriftMinSpeed && absAngle >= _cpuData.DriftAngle)
        {
            _isAngleDrifting = true;
        }
        else if (speed < _cpuData.DriftMinSpeed || absAngle < _cpuData.DriftExitAngle)
        {
            _isAngleDrifting = false;
        }

        // 従来の壁によるドリフト
        bool isWallAhead = Physics.BoxCast(
            _carTransform.position + _carTransform.forward * _cpuData.WallOriginHeight,
            _cpuData.WallBoxHalfExtents,
            _carTransform.forward,
            out RaycastHit hitInfo,
            _carTransform.rotation,
            GetWallSearchDistance(speed),
            _wallLayer
        );

        return _isAngleDrifting || isWallAhead;
    }
    private float SearchWall(float speed)
    {
        float searchDistance = GetWallSearchDistance(speed);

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
            searchDistance,
            _wallLayer
        );

        bool isLeftHit = Physics.BoxCast(
            center - side,
            _cpuData.WallBoxHalfExtents,
            _carTransform.forward,
            out RaycastHit leftHit,
            _carTransform.rotation,
            searchDistance,
            _wallLayer
        );

        float rightDistance = searchDistance;
        float leftDistance = searchDistance;

        if (isRightHit)
        {
            rightDistance = rightHit.distance;
        }

        if (isLeftHit)
        {
            leftDistance = leftHit.distance;
        }

        float rightDanger = 1f -
            Mathf.Clamp01(rightDistance / searchDistance);

        float leftDanger = 1f -
            Mathf.Clamp01(leftDistance / searchDistance);

        return leftDanger - rightDanger;
    }

}
