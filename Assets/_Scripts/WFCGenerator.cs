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
using System.Linq;

public class WFCGenerator : MonoBehaviour
{
    TerrainGridSystem tgs;

    [SerializeField]
    GameObject[] tiles = null;
    [SerializeField]
    int patternRadius = 1;

    bool finishedRendering = false;
    bool finishedGenerating = false;
    bool generatorIsStuck = false;

    bool[][] waveMatrix;
    List<List<(int, int)>> patterns;
    List<int> uniqueTileIDs;
    bool[][][] adjacencyMatrices;
    List<int> inputMap;
    List<int> uncollapsedNeighbors;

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
        Init();
        Analyze();
        // while (!finishedGenerating || !generatorIsStuck) //TODO count all cells instead
        for (int i = 0; i < 300; i++) 
        {
            Observe();
            Propagate();
        }
        return;
    }

    private void Init()
    {
        uniqueTileIDs = new List<int>();
        patterns = new List<List<(int, int)>>();
        inputMap = new List<int>();
        uncollapsedNeighbors = new List<int>();
        waveMatrix = new bool[tgs.cells.Count][];
    }

    private void Analyze()
    {
        GameObject terrain = null;
        foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (go.layer == 7)
            {
                terrain = go;
            }
        }
        if (terrain == null)
        {
            Debug.LogError("no terrain gameobject in biomes scene");
            return;
        }

        // link tileIDs of input map to cellIDs of grid
        for (int child = 0; child < terrain.transform.childCount; child++)
        {
            Transform tile = terrain.transform.GetChild(child);
            int ID = GetTileID(tile.gameObject);

            tgs.CellGetAtPosition(tile.position, true).tileID = ID;
            if (!uniqueTileIDs.Contains(ID))
            {
                uniqueTileIDs.Add(ID);
            }
            inputMap.Add(tgs.CellGetIndex(tgs.CellGetAtPosition(tile.position, true)));
            Destroy(tile.gameObject);
        }

        // fill pattern list
        if (inputMap == null || inputMap.Count == 0)
        {
            Debug.LogError("we're missing an input!");
            return;
        }
        foreach (var cellID in inputMap)
        {
            List<(int, int)> pattern = new List<(int, int)>();
            pattern.Add((cellID, tgs.cells[cellID].tileID));
            foreach (var cellIDNeighbor in tgs.CellGetNeighboursWithinRange(cellID, 1, patternRadius))
            {
                if ((tgs.cells[cellIDNeighbor].tileID == 0) && !uncollapsedNeighbors.Contains(cellIDNeighbor))
                {
                    uncollapsedNeighbors.Add(cellIDNeighbor);
                    Debug.Log("added uncollapsed Neighbor");
                }

                pattern.Add((cellIDNeighbor, tgs.cells[cellIDNeighbor].tileID)); // (cellID, tileID)
            }
            patterns.Add(pattern);
        }
        CalculateAdjacencyMatrices();


    }

    // calculate adjacency matrix from these patterns
    private void CalculateAdjacencyMatrices()
    {
        int n = uniqueTileIDs.Count;
        adjacencyMatrices = CreateJaggedArray<bool[][][]>(6, n, n);
        for (int cellSide = 0; cellSide < 6; cellSide++)
        {
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < n; j++)
                {
                    adjacencyMatrices[cellSide][i][j] = CheckAdjacency(uniqueTileIDs[i], uniqueTileIDs[j], cellSide); //TODO: check if tile i has neighbor j on this cellSide
                }
            }
        }

    }

    private bool CheckAdjacency(int tileID, int neighborTileID, int cellSide)
    {
        int side = 0;
        for (int i = 0; i < patterns.Count; i++)
        {
            int patternCellID = patterns[i][0].Item1;
            int patternTileID = patterns[i][0].Item2;

            if (cellSide == 1)
            {
                side = 6;
            } else if (cellSide == 4)
            {
                side = 7;
            } else
            {
                side = cellSide;
            }

            if ((patternTileID == tileID)
             && (tgs.cells[tgs.CellGetNeighbour(patternCellID, (CELL_SIDE) side)].tileID == neighborTileID))
            //TODO for range > 1: check other neighbors
            {
                return true;
            }
        }
        return false;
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
        int cellID = ChooseCell();
        if (cellID == -1)
        {

            return;
        }
        CollapseCell(cellID);

        foreach (var cell in tgs.CellGetNeighboursWithinRange(cellID, 1, patternRadius))
        {
            if (tgs.cells[cell].tileID <= 0)
            {
                tgs.cells[cell].tileID = 0;
                uncollapsedNeighbors.Add(cell);
            }
        }
    }

    private int ChooseCell()
    {
        // TODO: find most constrained cell, instead of first uncollapsed cell
        if (uncollapsedNeighbors.Count == 0)
        {
            return -1;
        }
        int cell = uncollapsedNeighbors[0];
        uncollapsedNeighbors.RemoveAt(0);
        return cell;
    }

    private void CollapseCell(int cellID)
    {
        for (int cellSide = 0; cellSide < 6; cellSide++)
        {
            int neighborTileID = uniqueTileIDs.IndexOf(tgs.cells[tgs.CellGetNeighbour(cellID, (CELL_SIDE)cellSide)].tileID);
            foreach (var possibleTile in uniqueTileIDs)
            {
                int possibleTileID = uniqueTileIDs.IndexOf(possibleTile);
                Debug.Log("cellSide: " + cellSide + "  i: "+ possibleTileID + "  j: " + neighborTileID);
                if (possibleTileID == -1 || neighborTileID == -1)
                {
                    continue;
                }
                if (adjacencyMatrices[cellSide][neighborTileID][possibleTileID])   // check if possible tileID has that neighbor
                {
                    tgs.cells[cellID].tileID = possibleTile;
                }
            }
            Debug.Log(cellSide);
        }
        return;
    }

    private void Propagate()
    {

        // update wave matrx
    }


    // TODO: embedd this in the chunk system to only display cells inside render distance
    void DisplayCells()
    {
        foreach (var cell in tgs.cells)
        {
            if (cell.tileID != 0)
            {
                Instantiate(tiles[cell.tileID], tgs.CellGetPosition(cell, true), Quaternion.identity);
            }
        }
        
        finishedRendering = true;
    }

    static T CreateJaggedArray<T>(params int[] lengths)
    {
        return (T)InitializeJaggedArray(typeof(T).GetElementType(), 0, lengths);
    }

    static object InitializeJaggedArray(Type type, int index, int[] lengths)
    {
        Array array = Array.CreateInstance(type, lengths[index]);
        Type elementType = type.GetElementType();

        if (elementType != null)
        {
            for (int i = 0; i < lengths[index]; i++)
            {
                array.SetValue(
                    InitializeJaggedArray(elementType, index + 1, lengths), i);
            }
        }

        return array;
    }
}
