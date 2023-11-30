using System;
using System.Text.RegularExpressions;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Security.Cryptography;
using TGS;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.VisualScripting;
using UnityEngine.Assertions;
using System.Runtime.CompilerServices;

public class WFCGenerator : MonoBehaviour
{
    TerrainGridSystem tgs;

    [SerializeField]
    GameObject[] tiles = null;

    [SerializeField]
    List<int> inputMap = null;

    [SerializeField]
    int patternRadius = 1;

    bool finishedRendering = false;
    bool finishedGenerating = false;
    bool generatorIsStuck = false;

    bool[][] waveMatrix;
    List<List<int>> patterns;
    List<int> tileIDs;
    List<bool[,]> adjacencyMatrices;

    // Start is called before the first frame update
    void Start()
    {
        // Get a reference to Terrain Grid System's API
        tgs = TerrainGridSystem.instance;
        Generate();
    }


    void Generate()
    {
        Init();
        Analzye();
        return;
        while (!finishedGenerating || !generatorIsStuck) //TODO count all cells instead
        {
            Observe();
            Propagate();
        }
    }

    private void Init()
    {
        tileIDs = new List<int>();
        adjacencyMatrices = new List<bool[,]>();
        patterns = new List<List<int>>();
    }

    private void Analzye()
    {
        GameObject[] sceneObjects = SceneManager.GetActiveScene().GetRootGameObjects();
        if (sceneObjects == null || sceneObjects.Length == 0)
        {
            Debug.LogError("no objects in biomes scene");
            return;
        }

        // link tileIDs of input map to cellIDs of grid
        foreach (var gameObject in sceneObjects) {
            if (gameObject.layer == 8)  // number of hexgridsnap layer, which only tiles have
            {
                int ID = GetTileID(gameObject);
                tgs.CellGetAtPosition(gameObject.transform.position, true).tileID = ID;
                if (!tileIDs.Contains(ID))
                {
                    tileIDs.Add(ID);
                }
                inputMap.Add(tgs.CellGetIndex(tgs.CellGetAtPosition(gameObject.transform.position, true)));
                Destroy(gameObject);
            }
        }

        // fill pattern list
        if (inputMap == null || inputMap.Count == 0)
        {
            Debug.LogError("we're missing an input!");
            return;
        }
        foreach (var cell in inputMap)
        {
            List<int> pattern = new List<int>();
            foreach (var neighbor in tgs.CellGetNeighboursWithinRange(cell, 1, patternRadius))
            {
                pattern.Add(tgs.cells[neighbor].tileID);
            }
            patterns.Add(pattern);
        }


        Debug.Log(patterns[12][0]);
        Debug.Log(tileIDs[0]);

        CalculateAdjacencyMatrices();

        Debug.Log(adjacencyMatrices[0]);
    }

    // calculate adjacency matrix from these patterns
    // TODO: track unique tile IDs (oben) to determine the dimension of the matrices.
    private void CalculateAdjacencyMatrices()
    {
        int n = tileIDs.Count;
        for (int cellSide = 0; cellSide < Enum.GetNames(typeof(CELL_SIDE_POINTY_TOP)).Length; cellSide++)
        {
            var matrix = new bool[n, n];
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    matrix[i, j] = true; //TODO: check if tile i is adjacent to tile j on this side
                }
            }
            adjacencyMatrices.Add(matrix);
        }

    }

    private bool[,] MirrorMatrix(bool[,] matrix)
    {
        int n = tileIDs.Count;
        for (int i = n-1; i > 0; i--)
        {
            for (int j = n-1; j > i; j--)
            {
                matrix[i, j] = matrix[j, i];
            }
        }
        return matrix;
    }

    private int GetTileID(GameObject gameObject)
    {
        try
        {
            return int.Parse(gameObject.name.Split('_')[1].Split(' ')[0]);
        } catch {
            Debug.Log("Error! Prefab naming convention is broken!" + gameObject.name);
            return 0;
        }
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
