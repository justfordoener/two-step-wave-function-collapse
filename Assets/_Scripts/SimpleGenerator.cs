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
    GameObject[] tiles = null;

    // Start is called before the first frame update
    void Start()
    {
        tgs = TerrainGridSystem.instance;
        FillCells();
        DisplayCells();
    }

    void FillCells()
    {
        foreach (var cell in tgs.cells)
        {
            int a = UnityEngine.Random.Range(0, tiles.Length);
            cell.tag = a;
        }
    }

    // TODO: include this in the chunk system, to only display cells inside render distance
    void DisplayCells()
    {
        foreach (var cell in tgs.cells)
        {
            Instantiate(tiles[cell.tag], tgs.CellGetPosition(cell, true), Quaternion.identity);
        }
    }
}
