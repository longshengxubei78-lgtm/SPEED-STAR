using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;
using XqLua;

public enum CarState
{
    Idle,
    Move,
    Drift,
    Air
}

public class CarController : MonoBehaviour, IKillable
{
    private const float StopSpeedThreshold = 0.1f;
    private const float InputThreshold = 0.01f;

    [Header("参照")]
    [SerializeField] private Rigidbody _myRigidbody = default;
    [FormerlySerializedAs("playerInput")]
    [SerializeField] private PlayerInput _playerInput = default;
    [SerializeField] private Transform _cameraTarget = default;
    [SerializeField] private WayPointNode _firstWayPoint = default;

    [Header("走行")]
    [SerializeField] private LayerMask _roadLayer = default;
    [SerializeField] private CarMoveParameters _moveParameters = default;
    [SerializeField] private BarrelRollParameters _barrelRollParameters = default;

    [Header("CPU Driver（ゴール後の自動運転）")]
    [SerializeField] private CPUData _cpuData = default;
    [SerializeField] private LayerMask _wallLayer = default;

    [Header("ホバー")]
    [SerializeField] private Transform[] _hoverAnchors = default; // 4隅を割り当てる
    [SerializeField] private float _hoverHeight = 0.45f;

    private InputReader _inputReader;
    private GroundDetector _groundDetector;
    private CarMove _carMove;
    private CarHover _hover;
    private BarrelRoll _barrelRoll;
    private NextWaypointSelector _waypointSelector;
    public WayPointNode CurrentWayPoint => _waypointSelector.CurrentWayPoint;

    private CarRespawn _respawn;
    private CameraTargetFollower _cameraTargetFollower;

    private CPUDrivingController _cpuDrivingController;
    private CarState _currentState = CarState.Idle;
    private float _lastHorizontalInput;
    private readonly Publisher<CarState, CarState> _onStateChanged = new Publisher<CarState, CarState>();

    public CarState CurrentState => _currentState;
    public IPublisher<CarState, CarState> OnStateChanged => _onStateChanged;
    public float Throttle { get; private set; }
    public float CurrentSpeed => _myRigidbody.linearVelocity.magnitude;
    public float MaxSpeed => _moveParameters.MaxSpeed;

    private void Awake()
    {
        _inputReader = new InputReader(_playerInput);
        _groundDetector = new GroundDetector(transform, _roadLayer);
        _carMove = new CarMove(_myRigidbody, transform, _moveParameters);
        _hover = new CarHover(_myRigidbody, transform, _hoverAnchors, _roadLayer, _hoverHeight);
        _barrelRoll = new BarrelRoll(_myRigidbody, _barrelRollParameters);
        _waypointSelector = new NextWaypointSelector(_firstWayPoint);
        _respawn = new CarRespawn(_myRigidbody);
        _cameraTargetFollower = new CameraTargetFollower(_myRigidbody, _cameraTarget);
        _cameraTargetFollower.SnapToCar();
    }

    public void FixedTick(bool autoDrive = false)
    {
        bool isAutoDriving = _cpuDrivingController != null;
        if (autoDrive != isAutoDriving)
        {
            SetAutoDrive(autoDrive);
        }

        GroundInfo ground = _groundDetector.GetGroundInfo();
        InputInfo input;
        if (autoDrive)
        {
            if (_currentState == CarState.Air && ground.isGrounded)
            {
                _waypointSelector.FindLandingWaypoint(transform);
            }

            input = _cpuDrivingController.GetInputInfo(playerGap: 0f, gridIndex: 1);
        }
        else
        {
            input = _inputReader.GetInputInfo();
        }

        _lastHorizontalInput = input.horizontal;
        if (input.vertical > InputThreshold)
        {
            Throttle = Mathf.Clamp01(input.vertical);
        }
        else
        {
            Throttle = 0f;
        }

        CarState next = EvaluateNextState(ground, input, CurrentSpeed);
        if (next != _currentState)
        {
            SwitchState(next);
        }

        UpdateMovement(ground, input);
    }

    private void SetAutoDrive(bool autoDrive)
    {
        // 車体の位置と速度を保ち、切り替え前の目標地点から走行を続ける。
        _waypointSelector = new NextWaypointSelector(CurrentWayPoint, allowPassedWaypoint: autoDrive);
        if (autoDrive)
        {
            // 自車を追走対象にしないよう、プレイヤー参照は渡さない。
            _cpuDrivingController = new CPUDrivingController(
                transform, _myRigidbody, _moveParameters, _cpuData,
                _waypointSelector, _wallLayer, playerRigidBody: null);
        }
        else
        {
            _cpuDrivingController = null;
        }
    }

    // カメラは描画フレームごとに動かす
    private void LateUpdate()
    {
        _cameraTargetFollower.Follow(_lastHorizontalInput, _currentState, Time.deltaTime);
    }

    private CarState EvaluateNextState(GroundInfo ground, InputInfo input, float speed)
    {
        if (!ground.isGrounded)
        {
            return CarState.Air;
        }

        bool hasMoveInput = Mathf.Abs(input.vertical) > InputThreshold;
        bool isMoving = speed > StopSpeedThreshold;

        if (!hasMoveInput && !isMoving)
        {
            return CarState.Idle;
        }

        if (input.isDrifted && isMoving)
        {
            return CarState.Drift;
        }

        return CarState.Move;
    }

    private void UpdateMovement(GroundInfo ground, InputInfo input)
    {
        switch (_currentState)
        {
            case CarState.Idle:
                _hover.FixedUpdate();
                break;

            case CarState.Move:
                _hover.FixedUpdate();
                _carMove.DriveUpdate(input, ground);
                _waypointSelector.UpdateCurrentWayPoint(transform);
                break;

            case CarState.Drift:
                _hover.FixedUpdate();
                _carMove.DriftUpdate(input, ground);
                _waypointSelector.UpdateCurrentWayPoint(transform);
                break;

            case CarState.Air:
                _barrelRoll.FixedTick();
                break;
        }
    }

    private void SwitchState(CarState newState)
    {
        CarState oldState = _currentState;
        _currentState = newState;

        // 状態に入ったときの処理。必要な状態だけ書く
        if (newState == CarState.Air)
        {
            _barrelRoll.BarrelRollStart();
        }

        _onStateChanged.Invoke(oldState, newState);
    }

    public void Kill()
    {
        Throttle = 0f;
        _respawn.Respawn(_waypointSelector);
        _cameraTargetFollower.SnapToCar();
        SwitchState(CarState.Idle);
    }
}
