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
    public List<Edge> children = new List<Edge>();
    public BIOME biome;
}
