using UnityEngine;

[CreateAssetMenu(fileName = "CPUData", menuName = "Scriptable Objects/CPUData")]
public class CPUData : ScriptableObject
{
    [SerializeField]
    private float _curveDistance = 10f;
    public float CurveDistance => _curveDistance;


    [SerializeField]
    private float _maxSteeringAngle = 45f;
    public float MaxSteeringAngle => _maxSteeringAngle;


    [Header("壁検出(BoxCast)")]
    [SerializeField]
    private float _wallSideOffset = 3f; // 車の中心から左右へずらす距離
    public float WallSideOffset => _wallSideOffset;

    [SerializeField]
    private float _wallOriginHeight = 0.5f; // 車の位置からの高さ
    public float WallOriginHeight => _wallOriginHeight;

    [SerializeField]
    private Vector3 _wallBoxHalfExtents = new Vector3(0.5f, 0.5f, 2f);
    public Vector3 WallBoxHalfExtents => _wallBoxHalfExtents;

    [SerializeField]
    private float _wallSearchDistance = 10f; // 低速時の検知距離(これが下限になる)
    public float WallSearchDistance => _wallSearchDistance;

    [SerializeField]
    private float _wallAvoidWeight = 1f;
    public float WallAvoidWeight => _wallAvoidWeight;

    [SerializeField, Min(0f)]
    private float _wallLookAheadTime = 0.5f; // 速度×この秒数 が WallSearchDistance を超えたら、その距離まで先を見る
    public float WallLookAheadTime => _wallLookAheadTime;

    [Header("ブレーキ判断")]
    [SerializeField]
    private float _forwardSearchDistance = 100f; // 前方の壁を見る距離(下限。速いときは制動距離+余裕まで自動で伸ばす)
    public float ForwardSearchDistance => _forwardSearchDistance;

    [SerializeField]
    private float _brakeMargin = 5f; // 壁の手前で止まりたい余裕(m)
    public float BrakeMargin => _brakeMargin;

    [SerializeField, Range(0.1f, 1f)]
    private float _brakeEfficiency = 0.7f; // 減速力の見積もり(小さいほど早めにブレーキ)
    public float BrakeEfficiency => _brakeEfficiency;

    [SerializeField] private float minBrakeSpeed = 1f;  // これ未満ではブレーキしない(後退防止)

    public float MinBrakeSpeed => minBrakeSpeed;

    [SerializeField] private float coastRatio = 0.7f;   // 停止距離が余裕の7割を超えたらアクセルを離す
    public float CoastRatio => coastRatio;   // 停止距離が余裕の7割を超えたらアクセルを離す

    [Header("カーブ判断(先読み・操舵・ドリフト)")]
    [SerializeField, Min(0f)]
    private float _curveLookAheadMin = 15f; // 低速時の先読み距離(m)
    public float CurveLookAheadMin => _curveLookAheadMin;

    [SerializeField, Min(0f)]
    private float _curveLookAheadTime = 1f; // 速度×この秒数 が先読み距離になる(速いほど早く曲がり始める)
    public float CurveLookAheadTime => _curveLookAheadTime;

    [SerializeField, Min(1f)]
    private float _steerFullAngle = 10f; // 先読み点への角度がこれ以上ならハンドル全開(±1)。未満は比例
    public float SteerFullAngle => _steerFullAngle;

    [SerializeField, Min(1f)]
    private float _driftAngle = 40f; // 先読み点への角度がこれ以上ならドリフト開始
    public float DriftAngle => _driftAngle;

    [SerializeField, Min(0f)]
    private float _driftExitAngle = 25f; // ドリフト中に角度がこれ未満になったら終了(境目でのチラつき防止)
    public float DriftExitAngle => _driftExitAngle;

    [SerializeField, Min(0f)]
    private float _driftMinSpeed = 5f; // 角度によるドリフトを許可する最低速度(m/s)。停止付近・リスポーン直後の誤爆防止
    public float DriftMinSpeed => _driftMinSpeed;

    [Header("ペース制御(プレイヤーとの競り合い)")]
    [SerializeField]
    private bool _usePaceControl = true; // OFFなら従来どおり(壁がなければ全開)
    public bool UsePaceControl => _usePaceControl;

    [SerializeField, Range(0.1f, 1f)]
    private float _paceMinRatio = 0.8f; // CPUがプレイヤーより十分前にいるときの速度倍率
    public float PaceMinRatio => _paceMinRatio;

    [SerializeField, Min(1f)]
    private float _paceMaxRatio = 1.2f; // 十分後ろのときの速度・直線での駆動力の最大倍率
    public float PaceMaxRatio => _paceMaxRatio;

    [SerializeField, Min(1f)]
    private float _paceGapRange = 30f; // 狙いの位置からこの距離(m)ずれると倍率が上限/下限に達する
    public float PaceGapRange => _paceGapRange;

    [SerializeField]
    private float _paceTargetGap = 0f; // 集団の基準位置(m)。+ならプレイヤーの後ろ、-なら前
    public float PaceTargetGap => _paceTargetGap;

    [SerializeField, Min(0f)]
    private float _paceSpacing = 8f; // 各CPUが狙う前後間隔(m)
    public float PaceSpacing => _paceSpacing;

    [SerializeField, Min(0f)]
    private float _paceMinSpeed = 15f; // プレイヤーが止まっていてもCPUが止まらないための下限速度(m/s)
    public float PaceMinSpeed => _paceMinSpeed;

    [SerializeField, Min(0.1f)]
    private float _paceSpeedChangeRate = 15f; // 目標速度を下げる最大速度(m/s²)。上げるときは2倍
    public float PaceSpeedChangeRate => _paceSpeedChangeRate;

    [SerializeField, Min(0.1f)]
    private float _throttleBand = 4f; // 目標より遅い量がこの値(m/s)でアクセル全開。小さいほどアクセルが荒くなる
    public float ThrottleBand => _throttleBand;

    [SerializeField, Min(0.1f)]
    private float _overspeedBrakeBand = 3f; // 目標速度超過時にアクセルを戻す幅(m/s)。ペース調整ではブレーキを踏まない
    public float OverspeedBrakeBand => _overspeedBrakeBand;
}
