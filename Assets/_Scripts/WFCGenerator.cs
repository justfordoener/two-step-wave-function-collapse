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

public class WFCGenerator : MonoBehaviour
{
    TerrainGridSystem tgs;

    [SerializeField]
    GameObject[] tiles = null;

    [SerializeField]
    List<GameObject> inputMap = null;

    bool finishedRendering = false;
    bool finishedGenerating = false;
    bool generatorIsStuck = false;

    bool[][] waveMatrix;
    List<byte[]> patterns;
    List<string> tileIDs;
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
        tileIDs = new List<string>();
        adjacencyMatrices = new List<bool[,]>();
    }

    private void Analzye()
    {
        GameObject[] sceneObjects = SceneManager.GetActiveScene().GetRootGameObjects();
        // detect input map and fill gameObjects into inputMap[]
        if (sceneObjects == null || sceneObjects.Length == 0)
        {
            Debug.LogError("no objects in biomes scene");
            return;
        }
        foreach (var gameObject in sceneObjects) {
            if (gameObject.layer == 8)  // number of hexgridsnap layer, which only tiles have
            {
                string ID = GetTileID(gameObject);
                Debug.Log(gameObject.name);
                if (!tileIDs.Contains(ID))
                {
                    tileIDs.Add(ID);
                }
                inputMap.Add(gameObject);
                Destroy(gameObject);
            }
        }

        // fill pattern list
        patterns = new List<byte[]>();
        if (inputMap == null || inputMap.Count == 0)
        {
            Debug.LogError("we're missing an input!");
            return;
        }
        foreach (var tile in inputMap) {
            byte[] pattern = new byte[Enum.GetNames(typeof(CELL_SIDE_POINTY_TOP)).Length];
            List<Cell> neigbours = tgs.CellGetNeighbours(tgs.CellGetAtPosition(tile.transform.position, true));
            for (int i = 0; i < neigbours.Count; i++)
            {
                pattern[i] = (byte)neigbours[i].index;
            }
            patterns.Add(pattern);
        }

        Debug.Log(patterns[12][0]);
        Debug.Log(tileIDs[0]);



        // calculate adjacency matrix from these patterns
        // TODO: track unique tile IDs (oben) to determine the dimension of the matrices.
        int n = tileIDs.Count;
        if (n > 100) {
            Debug.LogError("too many tile IDs");
        }
        for (int i = 0; i < Enum.GetNames(typeof(CELL_SIDE_POINTY_TOP)).Length; i++)
        {
            var matrix = new bool[n, n];
            for (int j = 0; j < n; j++)
            {
                for (int k = 0; k < n; k++)
                {
                    matrix[j, k] = true; //TODO
                }
            }
            // calculate half of the matrix and mirror it
        }
    }

    private string GetTileID(GameObject gameObject)
    {
        return gameObject.name.Split('_')[1].Split(' ')[0];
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
