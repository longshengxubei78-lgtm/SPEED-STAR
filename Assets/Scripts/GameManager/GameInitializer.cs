using System;
using UnityEngine;
using XqLua;
using XqLua.Extension;
//可能ならMVPパターンに
public class RaceInitializer : MonoBehaviour
{
    [SerializeField] private CarController _carController = default;
    [SerializeField] private SoundBank _soundBank = default;
    [SerializeField] private SpeedMeter _speedMeter = default;
    private Disposables _disposables;

    private void Start()
    {
        _disposables = new Disposables();

        CarSoundPresenter carSoundPresenter = new CarSoundPresenter(_soundBank);
        _carController.OnStateChanged.Subscribe(carSoundPresenter.OnDriftChanged).AddTo(_disposables);

    }

    private void LateUpdate()
    {
        _speedMeter.SetMeterValue(_carController.CurrentSpeed, _carController.MaxSpeed);
    }

    private void OnDestroy()
    {
        if (_disposables == null)
        {
            return;
        }

        _disposables.Dispose();
    }
}
