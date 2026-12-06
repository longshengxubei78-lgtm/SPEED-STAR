using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class WayPointConnector
{
    [MenuItem("Tools/WayPoint/Connect Children In Order")]
    private static void ConnectOpen() => Connect(false);

    [MenuItem("Tools/WayPoint/Connect Children In Order (Loop)")]
    private static void ConnectLoop() => Connect(true);

    private static void Connect(bool loop)
    {
        var parent = Selection.activeTransform;
        if (parent == null) return;

        // 直下の子を、ヒエラルキーの上から順に集める
        var nodes = new List<WayPointNode>();
        foreach (Transform child in parent)
            if (child.TryGetComponent(out WayPointNode n)) nodes.Add(n);

        if (nodes.Count < 2) return;

        int linkCount = loop ? nodes.Count : nodes.Count - 1;
        for (int i = 0; i < linkCount; i++)
            AddLink(nodes[i], nodes[(i + 1) % nodes.Count]);
    }

    private static void AddLink(WayPointNode from, WayPointNode to)
    {
        var so = new SerializedObject(from);
        var list = so.FindProperty("_nextWaypoints");

        // すでに入っていれば何もしない(手で作った分岐を壊さない)
        for (int i = 0; i < list.arraySize; i++)
            if (list.GetArrayElementAtIndex(i).objectReferenceValue == to) return;

        list.InsertArrayElementAtIndex(list.arraySize);
        list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = to;
        so.ApplyModifiedProperties();
    }
}