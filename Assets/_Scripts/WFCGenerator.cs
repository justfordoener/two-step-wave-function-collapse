using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Security.Cryptography;
using TGS;
using UnityEngine;
using UnityEngine.SceneManagement;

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
    System.Object[] adjacencyMatrices;

    // Start is called before the first frame update
    void Start()
    {
        // Get a reference to Terrain Grid System's API
        tgs = TerrainGridSystem.instance;
        Generate();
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
        GameObject[] sceneObjects = (GameObject[]) FindObjectsOfType(typeof(GameObject));
        if (sceneObjects == null || sceneObjects.Length == 0)
        {
            Debug.LogError("no objects in biomes scene");
            return;
        }
        foreach (var gameObject in sceneObjects) {
            if (gameObject.layer == 8)  // number of hexgridsnap layer, which all tiles have
            {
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
        Debug.Log(patterns[12][1]);
        Debug.Log(patterns[12][2]);
        Debug.Log(patterns[12][3]);
        Debug.Log(patterns[12][4]);
        Debug.Log(patterns[12][5]);


        // calculate adjacency matrix from these patterns
        // TODO: track unique tile IDs (oben) to determine the dimension of the matrices.
        for (int i = 0; i < Enum.GetNames(typeof(CELL_SIDE_POINTY_TOP)).Length; i++)
        {
            // calculate half of the matrix and mirror it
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
