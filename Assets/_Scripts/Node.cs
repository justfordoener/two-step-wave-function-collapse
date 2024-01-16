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
public class Node : MonoBehaviour
{
    [SerializeField]
    public GameObject tile;

    public BIOME biome;
    public bool hasLeaves;
    public float weight;
    public List<Node> children;

    public Node(BIOME b, bool l, float w)
    {
        hasLeaves = l;
        biome = b;
        weight = w;
    }

    public void SetChildren(GameObject node)
    {
        List<Node> c = new List<Node>();

        for (int i = 0; i < node.transform.childCount; i++)
        {
            Node child = node.transform.GetChild(i).gameObject.GetComponent<Node>();
            c.Add(child);
        }
        children = c;
    }
}
