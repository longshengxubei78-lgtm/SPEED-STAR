using System.Collections.Generic;
using UnityEngine;

public class GoalArea : MonoBehaviour
{
    [SerializeField] private RaceFlowManager _raceFlowManager = default;
    [SerializeField] private WayPointNode _goalNode;
    private int _cpuFinishCount;

    private readonly HashSet<CPUController> _finishedCPUs
        = new HashSet<CPUController>();

    private void OnTriggerEnter(Collider other)
    {
        if (_raceFlowManager._currentPhase != RacePhase.Racing)
        {
            return;
        }

        CPUController cpu = other.GetComponentInParent<CPUController>();
        if (cpu != null && cpu.CurrentWayPoint == _goalNode)
        {
            if (_finishedCPUs.Add(cpu))
            {
                _cpuFinishCount++;
            }

            return;
        }

        CarController player =
            other.GetComponentInParent<CarController>();
        if (player == null || player.CurrentWayPoint != _goalNode)
        {
            return;
        }
        int playerRank = _cpuFinishCount + 1;

        _raceFlowManager.FinishRace(playerRank);
    }
}
