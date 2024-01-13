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
    Lake
}

public class Node : MonoBehaviour
{
    [System.Serializable]
    public class NodeEntry
    {
        public GameObject child;
        public float weight;
    }
    public BIOME biome;
    public NodeEntry[] children;
}
