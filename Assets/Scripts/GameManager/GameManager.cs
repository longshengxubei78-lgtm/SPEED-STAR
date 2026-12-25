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
        RacePhase phase = _raceFlowManager._currentPhase;
        if (phase == RacePhase.Ready)
        {
            return;
        }

        // リザルト表示中も全車の走行とホバーを更新する。
        bool autoDrive = phase == RacePhase.Finished;
        _carController.FixedTick(autoDrive);
        _playerDistance = _course.Measure(_carController.transform.position, _playerDistance);
        for (int i = 0; i < _cpuController.Length; i++)
        {
            CPUController cpu = _cpuController[i];
            _cpuDistances[i] = _course.Measure(cpu.transform.position, _cpuDistances[i]);
            cpu.FixedTick(_playerDistance - _cpuDistances[i], i);
        }
    }
}
