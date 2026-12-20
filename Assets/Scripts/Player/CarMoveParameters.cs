using UnityEngine;

[CreateAssetMenu(fileName = "CarMoveParameters", menuName = "Car/Car Move Parameters")]
public class CarMoveParameters : ScriptableObject
{
    [Header("加速")]
    [Tooltip("前進方向に加える駆動力")]
    [SerializeField] private float _driveForce;

    [Tooltip("水平方向の最高速度")]
    [SerializeField] private float _maxSpeed;

    [Header("旋回")]
    [Tooltip("1秒あたりの旋回角度(度)")]
    [SerializeField] private float _turnSpeed = 60f;

    [Tooltip("ドリフト中の旋回量にかける倍率(入力の絶対値にさらに掛かる)")]
    [SerializeField] private float _driftTurnMultiplier = 1.5f;

    [Header("速度の保持率")]
    [Tooltip("60FPS換算で1フレームあたりに残す横方向速度の割合(小さいほど横滑りしにくい)")]
    [SerializeField] private float _sidewaysVelocityKeepRate = 0.3f;

    [Tooltip("ドリフト中、FixedUpdateごとに水平速度へ掛ける割合(小さいほど減速が強い)")]
    [SerializeField] private float _driftVelocityKeepRate = 0.99f;

    [Tooltip("減速率")]
    [SerializeField] private float _decelerationRate = 0.5f;
    [Tooltip("どのくらいの速度で曲がらなくなるか")]
    [SerializeField] private float _minTurnSpeed = 5f;

    public float DriveForce => _driveForce;
    public float MaxSpeed => _maxSpeed;
    public float TurnSpeed => _turnSpeed;
    public float DriftTurnMultiplier => _driftTurnMultiplier;
    public float SidewaysVelocityKeepRate => _sidewaysVelocityKeepRate;
    public float DriftVelocityKeepRate => _driftVelocityKeepRate;
    public float DecelerationRate => _decelerationRate;
    public float MinTurnSpeed => _minTurnSpeed;
}
