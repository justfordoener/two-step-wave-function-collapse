using JetBrains.Annotations;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEditor.Animations;
using UnityEngine;

public enum BIOME
{
    Root,
    ForestSparse,
    ForestDense,
    Forest,
    Meadow,
    Mountain,
    River,
    Lake,
    None
}

[System.Serializable]
public class NodeEntry
{
    public GameObject node;
    public float weight;
}

public class Node : MonoBehaviour
{
    public BIOME biome;
    public NodeEntry[] children;
    public bool isLeaf;

    public Node(NodeEntry[] n, BIOME b, bool l)
    {
        isLeaf = l;
        biome = b;
        children = n;
    }
}
