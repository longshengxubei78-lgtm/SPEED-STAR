using UnityEngine;

public class RaceInitializer : MonoBehaviour
{
    [SerializeField] private CarController _carController = default;
    [SerializeField] private SoundBank _soundBank = default;
    [SerializeField] private SpeedMeter _speedMeter = default;

    private RaceFlowManager _raceFlowManager;
    private CarSoundPresenter _carSound;

    private void Awake()
    {
        _raceFlowManager = FindFirstObjectByType<RaceFlowManager>();
    }
    private void Start()
    {
        _soundBank.Play("RaceBGM");
    }
    private void OnEnable()
    {
        _carSound = new CarSoundPresenter(_carController, _soundBank);
    }

    private void LateUpdate()
    {
        float speed = _carController.CurrentSpeed;
        float maxSpeed = _carController.MaxSpeed;
        bool finished = _raceFlowManager != null && _raceFlowManager._currentPhase == RacePhase.Finished;
        _carSound.Tick(speed, maxSpeed, _carController.Throttle, finished, Time.deltaTime);
        _speedMeter.SetMeterValue(speed, maxSpeed);
    }

    private void OnDisable()
    {
        _carSound?.Dispose();
        _carSound = null;
    }
    private void OnDestroy()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.StopBGM();
        }
    }
}
