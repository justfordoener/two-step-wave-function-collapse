using System;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using TGS;
using UnityEngine;

public class SimpleGenerator : MonoBehaviour
{
    TerrainGridSystem tgs;

    [SerializeField]
    GameObject[] gameObject = null;
    bool finishedRendering = false;

    // Start is called before the first frame update
    void Start()
    {
        // Get a reference to Terrain Grid System's API
        tgs = TerrainGridSystem.instance;
        Generate();
        DisplayCells();
    }

    void Generate()
    {
        foreach (var cell in tgs.cells)
        {
            int a = UnityEngine.Random.Range(0, gameObject.Length);
            cell.tag = a;
        }
        finishedRendering = true;
    }

    // TODO: include this in the chunk system, to only display cells inside render distance
    void DisplayCells()
    {
        foreach (var cell in tgs.cells)
        {
            Instantiate(gameObject[cell.tag], tgs.CellGetPosition(cell, true), Quaternion.identity);
        }
    }
}
