using UnityEngine;

public class GameManager : MonoBehaviour
{
    [SerializeField] private CarController _carController = default;
    [SerializeField] private CPUController[] _cpuController = default;
    [SerializeField] private RaceFlowManager _raceFlowManager = default;
    private CourseProgress _course;
    private float _playerDistance;
    private float[] _cpuDistances;

    private void Start()
    {
        _course = new CourseProgress(_carController.CurrentWayPoint);
        _cpuDistances = new float[_cpuController.Length];
    }

    private void FixedUpdate()
    {
        switch (_raceFlowManager._currentPhase)
        {
            case RacePhase.Ready:
                break;
            case RacePhase.Racing:
                _carController.FixedTick();
                _playerDistance = _course.Measure(_carController.transform.position, _playerDistance);
                for (int i = 0; i < _cpuController.Length; i++)
                {
                    CPUController cpu = _cpuController[i];
                    _cpuDistances[i] = _course.Measure(cpu.transform.position, _cpuDistances[i]);
                    cpu.FixedTick(_playerDistance - _cpuDistances[i], i);
                }
                break;
            case RacePhase.Finished:
                break;
        }
    }
}
