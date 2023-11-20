using System;
using System.Collections;
using System.Collections.Generic;
using System.Security.Cryptography;
using TGS;
using UnityEngine;


public class WFCGenerator : MonoBehaviour
{
    TerrainGridSystem tgs;

    [SerializeField]
    GameObject[] tiles = null;

    [SerializeField]
    GameObject[] inputMap = null;

    bool finishedRendering = false;
    bool finishedGenerating = false;
    bool generatorIsStuck = false;

    bool[][] waveMatrix;
    List<byte[]> patterns;
    System.Object[] adjacencyMatrices;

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
        Analzye();
        return;
        while (!finishedGenerating || !generatorIsStuck) //TODO count all cells instead
        {
            Observe();
            Propagate();
        }
    }

    private void Analzye()
    {
        // detect input map and fill gameObjects into inputMap[]

        // fill pattern list
        patterns = new List<byte[]>();
        if (inputMap == null)
        {
            Debug.LogError("we're missing an input!");
        }
        foreach (var cell in inputMap)
        {
            byte[] pattern = new byte[Enum.GetNames(typeof(CELL_SIDES_POINTY_TOP)).Length];
            List<Cell> neigbours = tgs.CellGetNeighbours(tgs.CellGetAtPosition(cell.transform.position, true));
            for (int i = 0; i < neigbours.Count; i++)
            {
                pattern[i] = (byte)neigbours[i].index;
            }
            patterns.Add(pattern);
            Debug.Log("hi");
        }

        Debug.Log(patterns[3][1]);
        

        // calculate adjacency matrix from these patterns
    }

    private void Observe()
    {
        Cell cell = ChooseCell();
        CollapseCell(cell);
    }

    private Cell ChooseCell()
    {
        // find most constrained cell
        return null;
    }

    private void CollapseCell(Cell cell)
    {
        // set bool value for this cell in wave matrix

        // set cell.tag to tileID
    }

    private void Propagate()
    {
    }


    // TODO: embedd this in the chunk system to only display cells inside render distance
    void DisplayCells()
    {
        foreach (var cell in tgs.cells)
        {
            if (tiles[cell.tag] != null) {
                Instantiate(tiles[cell.tag], tgs.CellGetPosition(cell, true), Quaternion.identity);
            }
        }
        finishedRendering = true;
    }
}
