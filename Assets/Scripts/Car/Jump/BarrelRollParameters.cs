using UnityEngine;

/// <summary>プレイヤーと CPU で共有できるバレルロールの調整値。各車の進行状態は BarrelRoll が持つ。</summary>
[CreateAssetMenu(fileName = "BarrelRollParameters", menuName = "Car/Barrel Roll Parameters")]
public sealed class BarrelRollParameters : ScriptableObject
{
    [Header("発動と初速")]
    [Tooltip("離陸時に必要なロールの速さ（度/秒）。左右とも絶対値で判定します。")]
    [SerializeField, Min(0f)] private float _thresholdDegPerSec = 45f;

    [Tooltip("離陸後に再判定する秒数。0 でも離陸の瞬間は一度判定します。")]
    [SerializeField, Min(0f)] private float _graceSeconds = 0.15f;

    [Tooltip("発動した瞬間に足す角速度の上限（rad/s）。すでに初速以上なら足しません。")]
    [SerializeField, Min(0f)] private float _kickDeltaSpeed = 3f;

    [Header("回転の緩急")]
    [Tooltip("回転開始時の目標角速度（rad/s）。")]
    [SerializeField, Min(0.01f)] private float _targetRollSpeed = 6f;

    [Tooltip("中盤の目標角速度と着地補正の上限（rad/s）。")]
    [SerializeField, Min(0.01f)] private float _peakRollSpeed = 12f;

    [Tooltip("一周直前の目標角速度（rad/s）。小さくすると姿勢を戻しやすくなります。")]
    [SerializeField, Min(0.01f)] private float _finishRollSpeed = 3f;

    [Tooltip("加速を終える位置。0.25 は 90° です。")]
    [SerializeField, Range(0.01f, 0.99f)] private float _accelerationEnd = 0.25f;

    [Tooltip("減速を始める位置。0.75 は 270° です。")]
    [SerializeField, Range(0.01f, 0.99f)] private float _brakingStart = 0.75f;

    [Tooltip("目標角速度への追従の強さ。大きすぎると回転が不安定になります。")]
    [SerializeField, Min(0f)] private float _rollSpeedGain = 20f;

    [Tooltip("回転中にピッチとヨーの角速度を抑える強さ。姿勢復帰中は使いません。")]
    [SerializeField, Min(0f)] private float _axisStabilityGain = 3f;

    [Header("ロール軸の姿勢復帰")]
    [Tooltip("車体の傾きに応じて水平に引き戻す強さ。")]
    [SerializeField, Min(0f)] private float _recoveryGain = 225f;

    [Tooltip("ロールの勢いに対するブレーキの強さ。")]
    [SerializeField, Min(0f)] private float _recoveryDamping = 26f;

    [Tooltip("復帰完了とみなす傾きの許容値（度）。")]
    [SerializeField, Min(0f)] private float _alignmentToleranceDeg = 1f;

    [Tooltip("復帰完了とみなすロール角速度の許容値（rad/s）。")]
    [SerializeField, Min(0f)] private float _rollRateTolerance = 0.02f;

    [Tooltip("真上や真下を向いたとき、上方向を決めるために必要な射影の長さ。短ければブレーキだけを使います。")]
    [SerializeField, Range(0.001f, 0.99f)] private float _minProjectedUpLength = 0.01f;

    [Header("着地予測")]
    [Tooltip("路面までの距離から残り時間を予測し、回転速度と復帰タイミングを補正します。")]
    [SerializeField] private bool _predictLanding = true;

    [Tooltip("着地予測の対象。車体や壁を除き、道路だけを選択します。")]
    [SerializeField] private LayerMask _roadMask = 1 << 7;

    [Tooltip("車体の原点から路面までの距離がこの値になると接地と予測します（m）。平地での GroundDetector に合わせます。")]
    [SerializeField, Min(0f)] private float _landingHeight = 2f;

    [Tooltip("着地前に姿勢復帰へ残す秒数。長くすると回転を早めに切り上げます。")]
    [SerializeField, Min(0f)] private float _recoveryTime = 0.15f;

    public float ThresholdDegPerSec => _thresholdDegPerSec;
    public float GraceSeconds => _graceSeconds;
    public float KickDeltaSpeed => _kickDeltaSpeed;
    public float TargetRollSpeed => _targetRollSpeed;
    public float PeakRollSpeed => _peakRollSpeed;
    public float FinishRollSpeed => _finishRollSpeed;
    public float AccelerationEnd => _accelerationEnd;
    public float BrakingStart => _brakingStart;
    public float RollSpeedGain => _rollSpeedGain;
    public float AxisStabilityGain => _axisStabilityGain;
    public float RecoveryGain => _recoveryGain;
    public float RecoveryDamping => _recoveryDamping;
    public float AlignmentToleranceDeg => _alignmentToleranceDeg;
    public float RollRateTolerance => _rollRateTolerance;
    public float MinProjectedUpLength => _minProjectedUpLength;
    public bool PredictLanding => _predictLanding;
    public LayerMask RoadMask => _roadMask;
    public float LandingHeight => _landingHeight;
    public float RecoveryTime => _recoveryTime;

    private void OnValidate()
    {
        _brakingStart = Mathf.Max(_brakingStart, _accelerationEnd);
        _targetRollSpeed = Mathf.Min(_targetRollSpeed, _peakRollSpeed);
        _finishRollSpeed = Mathf.Min(_finishRollSpeed, _peakRollSpeed);
    }
}
