using UnityEngine;
using UnityEngine.InputSystem;
using XqLua;

public class CPUController : MonoBehaviour
{
    public CarState _currentState = CarState.Idle;

    [SerializeField] private float _maxSpeed = 0.0f;
    [SerializeField] private float _moveForce = 0.0f;
    [SerializeField] private Rigidbody _myRigidbody = default;
    [SerializeField] private LayerMask _roadLayer = default;
    [SerializeField] private LayerMask _wallLayer = default;

    private CPUDrivingController _drivingController;
    private CarMove _driver;
    private GroundDetector _groundDetector;

    private const float _stopSpeedThreshold = 0.1f;
    private const float _inputThreshold = 0.01f;
    [SerializeField] private Transform[] _hoverAnchors = default; // タイヤを割り当てる
    private CarHover _hover;
    [SerializeField] private float _hoverHeight = 0.45f;
    private BarrelRoll _barrelRoll = default;
    [SerializeField] private CPUData _cpuData = default;
    [SerializeField] private WayPointsSetting _currentWayPoint = default;

    private void Awake()
    {
        _drivingController = new CPUDrivingController(transform, _cpuData, _currentWayPoint, _wallLayer);
        _groundDetector = new GroundDetector(transform, _roadLayer);
        _driver = new CarMove(_myRigidbody, transform, _moveForce, _maxSpeed);
        _hover = new CarHover(_myRigidbody, transform, _hoverAnchors, _roadLayer, _hoverHeight);
        _barrelRoll = new BarrelRoll(_myRigidbody, _groundDetector.GetGroundInfo());
    }
    public void FixedTick()
    {
        GroundInfo groundInfo = _groundDetector.GetGroundInfo();
        InputInfo inputInfo = _drivingController.GetInputInfo();

        FixedTick(groundInfo, inputInfo);
    }

    private CarState EvaluateNextState(GroundInfo ground, InputInfo input, float speed)
    {
        if (!ground.isGrounded)
        {
            return CarState.Air;
        }
        bool hasMoveInput = false;
        if (Mathf.Abs(input.vertical) > _inputThreshold)
        {
            hasMoveInput = true;
        }

        bool isMoving;
        if (speed > _stopSpeedThreshold)
        {
            isMoving = true;
        }
        else
        {
            isMoving = false;
        }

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
    private void FixedTick(GroundInfo groundInfo, InputInfo inputInfo)
    {
        float currentSpeed = _myRigidbody.linearVelocity.magnitude;
        CarState next = EvaluateNextState(groundInfo, inputInfo, currentSpeed);
        if (next != _currentState)
        {
            SwitchState(next);
        }


        switch (_currentState)
        {
            case CarState.Idle:
                _hover.FixedUpdate();
                break;

            case CarState.Move:
                _hover.FixedUpdate();
                _driver.DriveUpdate(inputInfo, groundInfo);
                break;

            case CarState.Drift:
                _hover.FixedUpdate();
                _driver.DriftUpdate(inputInfo, groundInfo);
                break;

            case CarState.Air:
                break;
        }
    }
    private void SwitchState(CarState newState)
    {
        CarState oldState = _currentState;
        Exit();
        _currentState = newState;
        Enter();
    }
    private void Enter()
    {
        switch (_currentState)
        {
            case CarState.Idle:
                break;
            case CarState.Move:
                break;
            case CarState.Drift:
                break;
            case CarState.Air:
                _barrelRoll.BarrelRollStart();
                break;
        }
    }

    private void Exit()
    {
        switch (_currentState)
        {
            case CarState.Idle:
                break;
            case CarState.Move:
                break;
            case CarState.Drift:
                break;
            case CarState.Air:
                break;
        }
    }
}
