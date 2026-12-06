using System.Collections.Generic;
using UnityEngine;

public class WayPointNode : MonoBehaviour
{
    [SerializeField] private List<WayPointNode> _nextWaypoints;

    public WayPointNode GetNextWaypoint()
    {
        int index = Random.Range(0, _nextWaypoints.Count);
        return _nextWaypoints[index];
    }
}