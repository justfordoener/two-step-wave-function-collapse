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
using System.Drawing;

public struct PatternCell
{
    public int cellID;
    public int tileID;
}

public class WFCGenerator : MonoBehaviour
{
    TerrainGridSystem tgs;

    [SerializeField]
    GameObject[] tiles = null;
    [SerializeField]
    int patternRadius = 1;
    [SerializeField]
    int repeats = 100;
    [SerializeField]
    bool debug = false;
    int patternSize = 7;

    bool[][] waveMatrix;
    List<List<PatternCell>> patternList;
    List<int> uniqueTileList;
    bool[][][] adjacencyMatrices;
    List<int> inputCellList;
    List<int> uncollapsedNeighbors;
    bool discard;
    int currentCell;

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

        DebugData();

        //TODO iterate over all cells instead
        for (int i = 0; i < repeats; i++) 
        {
            Observe();
            Propagate();
        }
        return;
    }

    private void Init()
    {
        foreach (var cell in tgs.cells)
        {
            cell.tileID = -1;
        }
        uniqueTileList = new List<int>();
        patternList = new List<List<PatternCell>>();
        inputCellList = new List<int>();
        uncollapsedNeighbors = new List<int>();
        waveMatrix = new bool[tgs.cells.Count][];
    }

    private void Analyze()
    {
        LinkTilesToGrid(ReadInput());

        CreatePatterns();

        InitUncollapsedNeighbors();

        CalculateAdjacencyMatrices();
    }

    private void LinkTilesToGrid(GameObject terrain)
    {
        if (terrain == null) return;
        for (int child = 0; child < terrain.transform.childCount; child++)
        {
            Transform tile = terrain.transform.GetChild(child);
            int tileID = GetTileID(tile.gameObject);
            if (tileID == -1) continue;
            int cellID = tgs.CellGetIndex(tgs.CellGetAtPosition(tile.position, true));
            if (!uniqueTileList.Contains(tileID))
            {
                uniqueTileList.Add(tileID);
            }
            inputCellList.Add(cellID);
            tgs.cells[cellID].tileID = tileID;
        }

        if (inputCellList == null || inputCellList.Count == 0)
        {
            Debug.LogError("we're missing an input!");
            return;
        }
    }

    private GameObject ReadInput()
    {
        foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (go.layer == 7)
            {
                return go;
            }
        }
        Debug.LogError("no terrain gameobject in biomes scene");
        return null;
    }

    private void CreatePatterns()
    {
        // go through all cells of inputMap
        // make new pattern
        // add the tile of each neighbor cell to the pattern
        // if one neighbor cell has no tile in it, throw pattern away (border cells)
        // else add pattern with tileIDs to the patternlist
        foreach (var cell in inputCellList)
        {
            List<PatternCell> pattern = MakePattern(tgs.CellGetNeighbours(cell));
            Debug.Log(pattern.Count);
            if(pattern.Count != 6)
            {
                continue;
            }
            PatternCell patternCell = new PatternCell();
            patternCell.cellID = cell;
            patternCell.tileID = tgs.cells[cell].tileID;
            pattern.Add(patternCell);
            patternList.Add(pattern);
        }
    }

    private List<PatternCell> MakePattern(List<Cell> cells)
    {
        List<PatternCell> result = new List<PatternCell>();
        foreach (var cell in cells)
        {
            PatternCell patCell = new PatternCell();
            int cellID = tgs.CellGetIndex(cell);
            patCell.cellID = cellID;
            patCell.tileID = tgs.cells[cellID].tileID;
            if (patCell.tileID != -1)
            {
                result.Add(patCell);
            } else
            {
                if (!uncollapsedNeighbors.Contains(cellID))
                {
                    uncollapsedNeighbors.Add(cellID);
                }
            }
        }
        return result;
    }

    private void InitUncollapsedNeighbors()
    {
        foreach (var neighbor in uncollapsedNeighbors)
        {
            tgs.cells[neighbor].possiblePatterns = patternList;
        }
    }
    private void CalculateAdjacencyMatrices()
    {
        int n = uniqueTileList.Count;
        adjacencyMatrices = CreateJaggedArray<bool[][][]>(6, n, n);
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
            {
                adjacencyMatrices[0][i][j] = CheckAdjacency(uniqueTileList[i], uniqueTileList[j], CELL_SIDE.TopLeft);
                adjacencyMatrices[1][i][j] = CheckAdjacency(uniqueTileList[i], uniqueTileList[j], CELL_SIDE.TopRight);
                adjacencyMatrices[2][i][j] = CheckAdjacency(uniqueTileList[i], uniqueTileList[j], CELL_SIDE.BottomRight);
                adjacencyMatrices[3][i][j] = CheckAdjacency(uniqueTileList[i], uniqueTileList[j], CELL_SIDE.BottomLeft);
                adjacencyMatrices[4][i][j] = CheckAdjacency(uniqueTileList[i], uniqueTileList[j], CELL_SIDE.Left);
                adjacencyMatrices[5][i][j] = CheckAdjacency(uniqueTileList[i], uniqueTileList[j], CELL_SIDE.Right);
            }
        }

    }

    // is there any pattern, where neighborTile is on cellSide of centerTile?
    private bool CheckAdjacency(int centerTile, int neighborTile, CELL_SIDE cellSide)
    {
        for (int i = 0; i < patternList.Count; i++)
        {
            int patternCell = patternList[i][0].cellID;
            int patternTile = patternList[i][0].tileID;

            if (patternTile == centerTile)
            {
                int neighborCell = tgs.CellGetNeighbour(patternCell, cellSide);
                // is this patterns neighborTile on cellSide the requested neighborTile?
                if (neighborCell <= 0) continue;   // this pattern has no neighbor on this side. try the next pattern!
                if (tgs.cells[neighborCell].tileID <= neighborTile)
                {
                    return true;
                }
            }
        }
        return false;
    }

    private void Observe()
    {
        Choose();

        Collapse();
    }

    private void Propagate()
    {
        UpdateUncollapsedNeighbors();
        // TODO: update wave matrix instead of updating only neighboring cells
    }

    private void Choose()
    {
        // TODO: find most constrained cell, instead of first uncollapsed cell
        if (uncollapsedNeighbors.Count == 0)
        {
            currentCell = -1;
        }
        int cell = uncollapsedNeighbors[0];
        uncollapsedNeighbors.RemoveAt(0);
        currentCell = cell;
    }

    private void Collapse()
    {
        if (currentCell == -1 || currentCell == null)
        {
            Debug.Log("no uncollapsed Cells left");
        }

        // determine possible patterns for this cell
        // choose one of them randomly
        int index = UnityEngine.Random.Range(0, tgs.cells[currentCell].possiblePatterns.Count);
        if (index < 0 || index >= tgs.cells[currentCell].possiblePatterns.Count) return;
        tgs.cells[currentCell].tileID = tgs.cells[currentCell].possiblePatterns[index][6].tileID;
    }

    private void UpdateUncollapsedNeighbors()
    {
        // add new neighbor cells to the list
        foreach (var cell in tgs.CellGetNeighboursWithinRange(currentCell, 1, patternRadius))
        {
            if (tgs.cells[cell].tileID < 0 && !uncollapsedNeighbors.Contains(cell))
            {
                uncollapsedNeighbors.Add(cell);
                tgs.cells[cell].possiblePatterns = patternList;
            }
        }

        // update possiblePatterns for each cell
        // check each possible pattern for each cell if its valid
        // remove all invalid patterns of a cell
        foreach (var cell in uncollapsedNeighbors)
        {
            List<List<PatternCell>> toRemove = new List<List<PatternCell>>();
            if (cell < 0) continue;
            foreach (var pattern in tgs.cells[cell].possiblePatterns) 
            {
                if (!IsPatternValid(cell, pattern))
                {
                    toRemove.Add(pattern);
                }
            }
            foreach (var pattern in toRemove)
            {
                tgs.cells[cell].possiblePatterns.Remove(pattern);
            }
        }
    }

    private bool IsPatternValid(int cell, List<PatternCell> pattern)
    {
        // a patterns is valid on this location, if all surrounding cells are either empty or match the tile of
        // the pattern on this side
        if (tgs.cells[cell].tileID != pattern[0].tileID) return false;

        int side = 0;
        for (int i = 1; i < pattern.Count; i++)
        {
            if (i == 1 || i == 4)
            {
                side++;
            }

            if (tgs.CellGetNeighbour(cell, (CELL_SIDE)side) <= 0)
            {
                continue;
            }

            if (tgs.cells[tgs.CellGetNeighbour(cell, (CELL_SIDE)side)].tileID != pattern[i].tileID)
            {
                return false;
            }

            side++;
        }
        return true;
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
            int neighborTileID = uniqueTileList.IndexOf(tgs.cells[tgs.CellGetNeighbour(cellID, (CELL_SIDE)cellSide)].tileID);
            foreach (var possibleTile in uniqueTileList)
            {
                int possibleTileID = uniqueTileList.IndexOf(possibleTile);
                if (possibleTileID == -1 || neighborTileID == -1)
                {
                    continue;
                }
                if (adjacencyMatrices[cellSide][neighborTileID][possibleTileID])   // check if possible tileID has that neighbor
                {
                    tgs.cells[cellID].tileID = possibleTile;
                }
            }
        }
        return;
    }

    private void Collapse(int cellID)
    {
        bool dieIsses = true;
        int neighborTileIndex = 0;
        int side = 0;

        for (int possibleTileIndex = 0; possibleTileIndex < uniqueTileList.Count; possibleTileIndex++)
        {
            dieIsses = false;
            for (int cellSide = 0; cellSide < 6; cellSide++)
            {
                int neighbor = tgs.CellGetNeighbour(cellID, (CELL_SIDE)side);
                if (neighbor < 0) continue;
                neighborTileIndex = uniqueTileList.IndexOf(tgs.cells[neighbor].tileID);

                if (cellSide == 1)
                {
                    side = 6;
                }
                else if (cellSide == 4)
                {
                    side = 7;
                }
                else
                {
                    side = cellSide;
                }
                if (possibleTileIndex == -1 || neighborTileIndex == -1)
                {
                    continue;
                }

                if (adjacencyMatrices[cellSide][neighborTileIndex][possibleTileIndex])   // check if possible tileID has that neighbor
                {
                    dieIsses = true;
                } else
                {
                    dieIsses = false;
                }
            }

            if (dieIsses)
            {
                tgs.cells[cellID].tileID = uniqueTileList[possibleTileIndex];
                return;
            }
        }
        return;
    }


    // TODO: embedd this in the chunk system to only display cells inside render distance
    void DisplayCells()
    {
        foreach (var cell in tgs.cells)
        {
            if (cell.tileID >= 0)
            {
                Instantiate(tiles[cell.tileID], tgs.CellGetPosition(cell, true), Quaternion.identity);
            }
        }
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

    private bool GetNeighbors(int cellID, out List<int> neighbors)
    {
        List<int> list = new List<int>();
        int row = tgs.cells[cellID].row;
        int col = tgs.cells[cellID].column;
        int colCount = tgs.columnCount;
        int rowCount = tgs.rowCount;
        bool full = true;
        list.Add(cellID);
        if ((col % colCount == 0) || (col + 1 % colCount == 0)) full = false;
        if ((row == rowCount - 1) || (row == 0)) full = false;
        list.Add(cellID + 1);
        list.Add(cellID - 1);
        if (row % 2 == 0)
        {
            list.Add(cellID + colCount);
            list.Add(cellID + colCount + 1);
            list.Add(cellID - colCount);
            list.Add(cellID - colCount + 1);
        } else
        {
            list.Add(cellID + colCount);
            list.Add(cellID + colCount - 1);
            list.Add(cellID - colCount);
            list.Add(cellID - colCount - 1);
        }
        neighbors = list;
        return full;
    }
    
    private int GetTileID(GameObject gameObject)
    {
        try
        {
            return int.Parse(gameObject.name.Split('_')[1].Split(' ')[0]);
        }
        catch
        {
            Debug.Log("Error! Prefab naming convention is broken!" + gameObject.name);
            return -1;
        }
    }

    private void DebugData()
    {
        foreach (var cell in tgs.CellGetNeighbours(150))
        {
            Debug.Log(cell.index);
        }
        foreach (var pattern in patternList)
        {
            Debug.Log(pattern[0].cellID + " tile: " + pattern[0].tileID);   //bottom left
            Debug.Log(pattern[1].cellID + " tile: " + pattern[1].tileID);   //bottom right
            Debug.Log(pattern[2].cellID + " tile: " + pattern[2].tileID);   //right
            Debug.Log(pattern[3].cellID + " tile: " + pattern[3].tileID);   //left
            Debug.Log(pattern[4].cellID + " tile: " + pattern[4].tileID);   //top right
            Debug.Log(pattern[5].cellID + " tile: " + pattern[5].tileID);   //top left
            Debug.Log(pattern[6].cellID + " tile: " + pattern[6].tileID);   //center
        }
        /*
        // matrices
        for (int i = 0; i < adjacencyMatrices.Length; i++)
        { 
            for (int k = 0; k < uniqueTileList.Count; k++)
            {
                for (int l = 0; l < uniqueTileList.Count; l++)
                {
                    Debug.Log("Matrix " + i + k + l + ": " + adjacencyMatrices[i][k][l]);
                }
            }
        }

        // patterns
        for (int i = 0; i < patternList.Count; i++)
        {
            Debug.Log("pattern" + i + ": " + 
                patternList[i][0].tileID + " " +
                patternList[i][1].tileID + " " +
                patternList[i][2].tileID + " " +
                patternList[i][3].tileID + " " +
                patternList[i][4].tileID + " " +
                patternList[i][5].tileID + " " +
                patternList[i][6].tileID);
            Debug.Log("pattern" + i + ": " +
                patternList[i][0].cellID + " " +
                patternList[i][1].cellID + " " +
                patternList[i][2].cellID + " " +
                patternList[i][3].cellID + " " +
                patternList[i][4].cellID + " " +
                patternList[i][5].cellID + " " +
                patternList[i][6].cellID);
        }
        */
    }
}
