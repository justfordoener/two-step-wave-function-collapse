using System.Collections;
using System.Collections.Generic;
using TGS;
using UnityEngine;

public class Tile : MonoBehaviour
{
    [SerializeField]
    int cellID = -1;
    [SerializeField]
    int row = -1;
    [SerializeField]
    int col = -1;

    TerrainGridSystem tgs;
    // Start is called before the first frame update
    void Start()
    {
        tgs = TerrainGridSystem.instance;
        cellID = tgs.CellGetIndex(tgs.CellGetAtPosition(transform.position, true));
        gameObject.name = gameObject.name + " " + cellID;
        row = tgs.cells[cellID].row;
        col = tgs.cells[cellID].column;
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
