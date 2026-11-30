using UnityEngine;

public class WayPointsSetting : MonoBehaviour
{
    [SerializeField] private WayPointsSetting _nextPoint;

    public WayPointsSetting GetNextWaypoint()
    {
        return _nextPoint;
    }
}