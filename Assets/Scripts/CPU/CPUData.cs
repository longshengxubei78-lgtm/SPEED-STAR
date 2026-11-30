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


    [SerializeField]
    private float _accelerationDistance = 30f;
    public float AccelerationDistance => _accelerationDistance;

    [SerializeField]
    private float _decelerationDistance = 50f;
    public float DecelerationDistance => _decelerationDistance;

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
}
