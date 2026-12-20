using System.Collections.Generic;
using UnityEngine;

// 全車で同じ中心線を使い、走行レーンや通過したWaypoint数によらず距離を比較する。
public sealed class CourseProgress
{
    private readonly List<Segment> _segments = new List<Segment>();
    private readonly float _lapLength;

    private readonly struct Segment
    {
        public readonly Vector3 start;
        public readonly Vector3 direction;
        public readonly float length;
        public readonly float distance;

        public Segment(Vector3 from, Vector3 to, float startDistance)
        {
            start = from;
            direction = (to - from).normalized;
            length = Vector3.Distance(from, to);
            distance = startDistance;
        }
    }

    public CourseProgress(WayPointNode first)
    {
        var nodes = new List<WayPointNode>();
        var indices = new Dictionary<WayPointNode, int>();
        WayPointNode node = first;
        while (node != null && !indices.ContainsKey(node))
        {
            indices.Add(node, nodes.Count);
            nodes.Add(node);
            node = node.CenterNext;
        }

        // MainSceneのスタート専用ノードはゴール側と重なる。閉じた区間だけを使う。
        int startIndex = node != null ? indices[node] : 0;
        float distance = 0f;
        for (int i = startIndex; i < nodes.Count; i++)
        {
            WayPointNode next = nodes[i].CenterNext;
            if (next == null) break;

            var segment = new Segment(nodes[i].transform.position, next.transform.position, distance);
            if (segment.length < 0.001f) continue;

            _segments.Add(segment);
            distance += segment.length;
        }
        _lapLength = node != null ? distance : 0f;
    }

    public float Measure(Vector3 position, float previousDistance)
    {
        float bestSqr = float.PositiveInfinity;
        float distance = previousDistance;
        foreach (Segment segment in _segments)
        {
            Vector3 offset = position - segment.start;
            float along = Mathf.Clamp(Vector3.Dot(offset, segment.direction), 0f, segment.length);
            float sqr = (offset - segment.direction * along).sqrMagnitude;
            if (sqr >= bestSqr) continue;

            bestSqr = sqr;
            distance = segment.distance + along;
        }

        // 周回の境目でも前フレームに最も近い周の距離に繋げる。
        if (_lapLength > 0f)
        {
            distance += Mathf.Round((previousDistance - distance) / _lapLength) * _lapLength;
        }
        return distance;
    }
}
