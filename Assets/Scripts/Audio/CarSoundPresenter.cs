using System;
using UnityEngine;

public sealed class CarSoundPresenter : IDisposable
{
    private const string Idle = "Idle";
    private const string Accel = "Accel";
    private const string Drift = "Drift";

    private readonly SoundBank _bank;
    private readonly IDisposable _subscription;
    private CarState _state;
    private float _idleVolume;
    private float _accelVolume;
    private float _driftVolume;
    private float _enginePitch = 0.7f;

    public CarSoundPresenter(CarController car, SoundBank bank)
    {
        _bank = bank;
        // スタート待ちでは状態変化が発生しないため、初期状態も読み取る。
        _state = car.CurrentState;
        _subscription = car.OnStateChanged.Subscribe((_, state) => _state = state);
    }

    public void Tick(float speed, float maxSpeed, float throttle, bool finished, float deltaTime)
    {
        // 惰性走行では回転音を小さく残し、低速になるにつれてアイドリングに戻す。
        float speedRatio = Mathf.InverseLerp(0f, maxSpeed, speed);
        float blend = _state == CarState.Idle ? 0f : Mathf.Max(throttle, Mathf.InverseLerp(1f, 12f, speed));
        float accel = blend * Mathf.Lerp(0.28f, 1f, throttle);
        float skid = _state == CarState.Drift ? Mathf.InverseLerp(1f, 18f, speed) : 0f;
        float pitch = 0.65f + Mathf.Sqrt(speedRatio) + 0.2f * throttle;

        _idleVolume = Mathf.MoveTowards(_idleVolume, finished ? 0f : 1f - blend, deltaTime * 7f);
        _accelVolume = Mathf.MoveTowards(_accelVolume, finished ? 0f : accel, deltaTime * 7f);
        _driftVolume = Mathf.MoveTowards(_driftVolume, finished ? 0f : skid, deltaTime * 12f);
        _enginePitch = Mathf.MoveTowards(_enginePitch, pitch, deltaTime * 3f);

        _bank.SetLoop(Idle, _idleVolume);
        _bank.SetLoop(Accel, _accelVolume, _enginePitch);
        _bank.SetLoop(Drift, _driftVolume, Mathf.Lerp(0.9f, 1.1f, speedRatio));
    }

    public void Dispose()
    {
        _subscription.Dispose();
        if (_bank == null) return;

        _bank.Stop(Idle);
        _bank.Stop(Accel);
        _bank.Stop(Drift);
    }
}
