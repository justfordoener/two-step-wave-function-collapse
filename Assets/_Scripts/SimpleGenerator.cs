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

    // Start is called before the first frame update
    void Start()
    {
        // Get a reference to Terrain Grid System's API
        tgs = TerrainGridSystem.instance;
        Generate();
    }

    void Generate()
    {
        foreach (var cell in tgs.cells)
        {
            int a = UnityEngine.Random.Range(0, gameObject.Length);
            Instantiate(gameObject[a], tgs.CellGetPosition(cell, true), Quaternion.identity);

        }
    }
}
