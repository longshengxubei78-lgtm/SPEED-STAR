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
    private float _wallSearchDistance = 10f;
    public float WallSearchDistance => _wallSearchDistance;

    [SerializeField]
    private float _wallAvoidWeight = 1f;
    public float WallAvoidWeight => _wallAvoidWeight;

    [Header("ブレーキ判断")]
    [SerializeField]
    private float _forwardSearchDistance = 100f; // 前方の壁を見る距離
    public float ForwardSearchDistance => _forwardSearchDistance;

    [SerializeField]
    private float _brakeMargin = 5f; // 壁の手前で止まりたい余裕(m)
    public float BrakeMargin => _brakeMargin;

    [SerializeField, Range(0.1f, 1f)]
    private float _brakeEfficiency = 0.7f; // 減速力の見積もり(小さいほど早めにブレーキ)
    public float BrakeEfficiency => _brakeEfficiency;

}
