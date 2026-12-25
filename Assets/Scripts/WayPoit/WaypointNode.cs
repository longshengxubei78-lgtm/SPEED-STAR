using System.Collections.Generic;
using UnityEngine;

public class WayPointNode : MonoBehaviour
{
    [SerializeField] private List<WayPointNode> _nextWaypoints;

    private bool _isSelected = false;
    // 左・中央・右の候補から、車線選択の乱数を消費せずに基準線を辿る。
    public WayPointNode CenterNext
    {
        get
        {
            if (_nextWaypoints == null || _nextWaypoints.Count == 0)
            {
                return null;
            }
            return _nextWaypoints[_nextWaypoints.Count / 2];
        }
        private set { }
    }

    public WayPointNode GetLaneNext(int gridIndex)
    {
        if (_nextWaypoints != null && _nextWaypoints.Count == 3)
        {
            return _nextWaypoints[gridIndex % 3];
        }
        return CenterNext;
    }
    public WayPointNode GetNextWaypoint()
    {
        int index = Random.Range(0, _nextWaypoints.Count);


        _isSelected = false; // ノード解放

        for (int i = 0; i < _nextWaypoints.Count; i++)
        {
            if (_nextWaypoints[index].TryGetWaypoint())
            {
                return _nextWaypoints[index];
            }

            index = (index + 1) % _nextWaypoints.Count; // 隣の候補へ
        }

        return _nextWaypoints[index];
    }
    public bool TryGetWaypoint()
    {
        if(_isSelected)
        {
            return false;
        }
        _isSelected = true;
        return true;
    }
}