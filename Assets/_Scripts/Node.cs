using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum BIOME
{
    Forest,
    Meadow
}

public class Node : MonoBehaviour
{
    public List<Node> children = new List<Node>();
    public double weight;
    public BIOME biome;
}
