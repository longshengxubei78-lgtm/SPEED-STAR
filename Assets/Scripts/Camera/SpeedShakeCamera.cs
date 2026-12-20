using Unity.Cinemachine;
using UnityEngine;

public class SpeedShakeCamera : MonoBehaviour
{
    [SerializeField] private Rigidbody _rb;
    [SerializeField] private CameraShake _cameraShake;
    [SerializeField] private float _speedThreshold = 10f;
    [SerializeField] private float _maxSpeedForFullShake = 20f;
    [SerializeField, Range(0f, 1f)] private float _maxCameraShakeValue = 0.16f;
    [SerializeField, Range(0f, 12f)] private float _fieldOfViewBoost = 6f;

    private CinemachineCamera _camera;
    private float _baseFieldOfView;
    private float _speedBlend;

    private void OnEnable()
    {
        _camera = _cameraShake != null ? _cameraShake.ChaseCamera : null;
        if (_camera != null)
        {
            _baseFieldOfView = _camera.Lens.FieldOfView;
        }
    }

    private void Update()
    {
        if (_camera == null) return;

        float speed = Vector3.ProjectOnPlane(_rb.linearVelocity, Vector3.up).magnitude;
        float target = Mathf.InverseLerp(_speedThreshold, _maxSpeedForFullShake, speed);
        _speedBlend = Mathf.Lerp(_speedBlend, target, 1f - Mathf.Exp(-4f * Time.deltaTime));
        _camera.Lens.FieldOfView = _baseFieldOfView + _fieldOfViewBoost * _speedBlend;
        _cameraShake.SetShake(_maxCameraShakeValue * _speedBlend, 0.8f * _speedBlend);
    }

    private void OnDisable()
    {
        _speedBlend = 0f;
        if (_camera == null) return;

        _camera.Lens.FieldOfView = _baseFieldOfView;
        if (_cameraShake != null) _cameraShake.StopShake();
    }
}
