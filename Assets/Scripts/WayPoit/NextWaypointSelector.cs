using UnityEngine;

public class NextWaypointSelector
{
    private const float ReachDistance = 50f;
    private const float LandingSearchRadius = 300f;
    private const int MaxHits = 16;

    private readonly Collider[] _hitBuffer = new Collider[MaxHits];
    private readonly bool _allowPassedWaypoint;
    private WayPointNode _currentWayPoint;

    public WayPointNode CurrentWayPoint => _currentWayPoint;

    public NextWaypointSelector(WayPointNode firstWayPoint, bool allowPassedWaypoint = false)
    {
        _currentWayPoint = firstWayPoint;
        _allowPassedWaypoint = allowPassedWaypoint;
    }
    public WayPointNode GetNextWayPoint()
    {
        WayPointNode next = _currentWayPoint.GetNextWaypoint();
        return next;
    }
    public WayPointNode UpdateCurrentWayPoint(Transform carTransform)
    {
        if (_currentWayPoint == null) 
        {
            return null;
        }

        float sqrDistance = FlatSqrDistance(carTransform.position, _currentWayPoint.transform.position);
        if (sqrDistance < ReachDistance * ReachDistance ||
            (_allowPassedWaypoint && sqrDistance < LandingSearchRadius * LandingSearchRadius &&
             HasPassedWaypoint(carTransform.position)))
        {
            WayPointNode next = _currentWayPoint.GetNextWaypoint();
            if (next != null)
            {
                _currentWayPoint = next;
            }
        }
        return _currentWayPoint;
    }

    // 高速コーナーで目標の横を通り過ぎたCPUが、背後の地点に引き返すのを防ぐ。
    private bool HasPassedWaypoint(Vector3 position)
    {
        WayPointNode next = _currentWayPoint.CenterNext;
        if (next == null)
        {
            return false;
        }

        Vector3 current = _currentWayPoint.transform.position;
        Vector3 forward = next.transform.position - current;
        forward.y = 0f;

        return Vector3.Dot(position - current, forward) > 0f;
    }

    public WayPointNode FindLandingWaypoint(Transform carTransform)
    {
        int count = Physics.OverlapSphereNonAlloc(
            carTransform.position, LandingSearchRadius, _hitBuffer);

        WayPointNode nearest = null;
        float nearestSqr = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            if (!_hitBuffer[i].TryGetComponent(out WayPointNode waypoint))
            {
                continue;
            }

            float sqr = FlatSqrDistance(carTransform.position, waypoint.transform.position);
            if (sqr < nearestSqr)
            {
                nearestSqr = sqr;
                nearest = waypoint;
            }
        }

        if (nearest != null)
        {
            _currentWayPoint = nearest;
        }
        return _currentWayPoint;
    }

    private static float FlatSqrDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return (a - b).sqrMagnitude;
    }
}
