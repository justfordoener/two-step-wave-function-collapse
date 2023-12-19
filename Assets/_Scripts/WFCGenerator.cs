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
using System.Threading.Tasks;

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

        //DebugData();

        //TODO iterate over tgs.cells.size instead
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

        CalculateAdjacencyMatrices();

        UpdateUncollapsedNeighbors();

        //DebugUncollapsedNeighbors();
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

        foreach (var cell in tgs.cells)
        {
            cell.possiblePatterns = new List<List<PatternCell>>(patternList);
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

    private void CalculateAdjacencyMatrices()
    {
        int n = uniqueTileList.Count;
        adjacencyMatrices = CreateJaggedArray<bool[][][]>(6, n, n);
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
            {
                adjacencyMatrices[0][i][j] = CheckAdjacency(uniqueTileList[i], uniqueTileList[j], 0);//bottom left
                adjacencyMatrices[1][i][j] = CheckAdjacency(uniqueTileList[i], uniqueTileList[j], 1);//bottom right
                adjacencyMatrices[2][i][j] = CheckAdjacency(uniqueTileList[i], uniqueTileList[j], 2);//right
                adjacencyMatrices[3][i][j] = CheckAdjacency(uniqueTileList[i], uniqueTileList[j], 3);//left
                adjacencyMatrices[4][i][j] = CheckAdjacency(uniqueTileList[i], uniqueTileList[j], 4);//top right
                adjacencyMatrices[5][i][j] = CheckAdjacency(uniqueTileList[i], uniqueTileList[j], 5);//top left
            }
        }
    }

    private void UpdateUncollapsedNeighbors()
    {
        foreach (var neighbor in uncollapsedNeighbors)
        {
            foreach (var pattern in patternList)
            {
                if (!PatternFitsHere(neighbor, pattern))
                {
                    tgs.cells[neighbor].possiblePatterns.Remove(pattern);
                }
            }
        }
    }

    private bool PatternFitsHere(int cell, List<PatternCell> pattern)
    {
        // if all neighbors match this pattern, return true
        List<Cell> neighbors = tgs.CellGetNeighbours(cell);
        for (int i = 0; i < neighbors.Count; i++)
        {
            // match, if neighbor tileID is either -1 or equal to pattern tileID
            if (neighbors[i].tileID == -1) continue;
            int neighborTileIndex = uniqueTileList.IndexOf(neighbors[i].tileID);
            int tileIndex = uniqueTileList.IndexOf(pattern[6].tileID);
            if (!adjacencyMatrices[i][tileIndex][neighborTileIndex])
            {
                return false;
            }
        }
        return true;
    }

    // is there any pattern, where neighborTile is on cellSide of centerTile?
    private bool CheckAdjacency(int centerTile, int neighborTile, int cellSide)
    {
        foreach (var pattern in patternList)
        {
            int patternCenterTile = pattern[6].tileID;
            int patternNeighborTile = pattern[cellSide].tileID;
            
            if ((patternCenterTile ==  centerTile) && (patternNeighborTile == neighborTile))
            {
                return true;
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
        //add new neighbors
        foreach (var neighbor in tgs.CellGetNeighbours(tgs.cells[currentCell]))
        {
            if (!uncollapsedNeighbors.Contains(tgs.CellGetIndex(neighbor)))
            {
                uncollapsedNeighbors.Add(tgs.CellGetIndex(neighbor));
            }
        }


        //remove tile options for this new neighbors
        UpdateUncollapsedNeighbors(); //TODO make it recursive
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

        // choose one of the possible patterns randomly
        // TODO: choose based on DAG weights
        int index = UnityEngine.Random.Range(0, tgs.cells[currentCell].possiblePatterns.Count);
        if (index < 0 || index >= tgs.cells[currentCell].possiblePatterns.Count) return;
        tgs.cells[currentCell].tileID = tgs.cells[currentCell].possiblePatterns[index][6].tileID;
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

    private void DebugUncollapsedNeighbors()
    {
        foreach (var n in uncollapsedNeighbors)
        {
            Debug.Log("pattern count of " + n + ": " + tgs.cells[n].possiblePatterns.Count);
        }
    }
    private void DebugData()
    {
        // pattern
        foreach (var pattern in patternList)
        {
            Debug.Log(pattern[0].cellID + " tile: " + pattern[0].tileID);   //bottom left
            Debug.Log(pattern[1].cellID + " tile: " + pattern[1].tileID);   //bottom right
            Debug.Log(pattern[2].cellID + " tile: " + pattern[2].tileID);   //right
            Debug.Log(pattern[3].cellID + " tile: " + pattern[3].tileID);   //left
            Debug.Log(pattern[4].cellID + " tile: " + pattern[4].tileID);   //top right
            Debug.Log(pattern[5].cellID + " tile: " + pattern[5].tileID);   //top left
            Debug.Log(pattern[6].cellID + " tile: " + pattern[6].tileID);   //center
            Debug.Log(" ");
        }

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
            Debug.Log(" ");
        }

        // neigbors

    }

}
