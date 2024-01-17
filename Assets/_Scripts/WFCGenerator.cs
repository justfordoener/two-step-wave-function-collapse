using System;
using System.Collections.Generic;
using TGS;
using UnityEngine;
using UnityEngine.SceneManagement;

public struct PatternCell
{
    public int cellID;
    public int tileID;
}

public struct Pattern
{
    public int center;
    public int topRight;
    public int right;
    public int bottomRight;
    public int bottomLeft;
    public int left;
    public int topLeft;

    public bool Equals(int a, int b)
    {
        if (a == -1 || b == -1 || a == b)
        {
            return true;
        }
        return false;
    }
    public bool PatternMatch(Pattern toMatch)
    {
        if (center == toMatch.center
            && Equals(topRight, toMatch.topRight)
            && Equals(right, toMatch.right)
            && Equals(bottomRight, toMatch.bottomRight)
            && Equals(bottomLeft, toMatch.bottomLeft)
            && Equals(left, toMatch.left)
            && Equals(topLeft, toMatch.topLeft))
        {
            return true;
        }
        return false;
    }

    public bool PatternMatchRotation(Pattern toMatch)
    {
        for (int i = 0; i < 6; i++)
        {
            if (PatternMatch(toMatch))
            {
                return true;
            }
            RotateMeClockwise();
        }
        return false;
    }

    public void RotateMeClockwise()
    {
        int oldTopRight = topRight;
        topRight = topLeft;
        topLeft = left;
        left = bottomLeft;
        bottomLeft = bottomRight;
        bottomRight = right;
        right = oldTopRight;
    }
}

[System.Serializable]
public struct LayerFields
{
    public int terrain;
    public int DAG;
}


public class WFCGenerator : MonoBehaviour
{
    public const int                    HEXAGONAL_DIRECTIONS = 6;
    [SerializeField] LayerFields        layers;
    [SerializeField] GameObject[]       tiles = null;    
    [SerializeField] int                repeats = 100;    
    [SerializeField] bool               debug = false;
    [SerializeField] bool               removeInputTiles = false;
    [SerializeField] int                startCell = 525;
    TerrainGridSystem                   tgs;
    bool[][][]                          adjacencyMatrices;
    int                                 currentCell;
    SortedList<int, int>                uncollapsedCells;     // <cells[cellID].possiblePatterns.size, cellID>
    Node[]                              territoryDAGs;        
    List<Pattern>                       patterns;             
    List<int>                           inputCells;           
    List<int>                           tileIDs;              // according to GameObject[] tiles      


    [SerializeField] Node[] territoryNodes;         //TODO: remove
    List<List<PatternCell>> patternList;            //TODO: remove
    List<int> uniqueTileList;                       //TODO: remove
    List<int> inputCellList;                        //TODO: remove
    List<int> uncollapsedNeighbors;                 //TODO: remove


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

        if (debug) DebugData();

        //TODO iterate over tgs.cells.size instead
        if (repeats > tgs.cells.Count) repeats = tgs.cells.Count;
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
        uniqueTileList          = new List<int>();
        patternList             = new List<List<PatternCell>>();
        inputCellList           = new List<int>();
        uncollapsedNeighbors    = new List<int>();
        territoryNodes          = new Node[tgs.territories.Count];
    }

    private void Analyze()
    {
        LinkTilesToGrid(ReadInput(layers.terrain));

        LinkTerritoriesToDAG(ReadInput(layers.DAG));

        CreatePatterns();

        CalculateAdjacencyMatrices();

        UpdateUncollapsedNeighbors();

        if (debug) DebugUncollapsedNeighbors();

        if (removeInputTiles) InitStartCell();

        DestroyAllTiles(ReadInput(layers.terrain));
    }

    private void InitStartCell()
    {
        foreach (var cell in tgs.cells)
        {
            cell.tileID = -1;
        }
        uncollapsedNeighbors.Clear();
        uncollapsedNeighbors.Add(startCell);
        tgs.cells[startCell].possiblePatterns = patternList;
    }

    private void LinkTerritoriesToDAG(GameObject dag)
    {
        // TODO: check if DAG is valid

        // fill TerritoryNodes
        for (int i = 0; i < tgs.territories.Count; i++)
        {
            Node root = dag.GetComponent<Node>();
            territoryNodes[i] = FillDAG(root, dag);
            Debug.Log(territoryNodes[i].biome);
        }
    }

    private Node FillDAG(Node parentNode, GameObject dag)
    {
        if (parentNode.hasLeaves)
        {
            return parentNode;
        }

        float rng = UnityEngine.Random.Range(0.0f, 1.0f);
        float lastWeight = 0.0f;
        for (int i = 0; i < dag.transform.childCount; i++)
        {
            GameObject child = dag.transform.GetChild(i).gameObject;
            float childWeight = child.GetComponent<Node>().weight + lastWeight;
            if (rng < childWeight)
            {
                Node node = child.GetComponent<Node>();
                node.SetChildren(child);
                return FillDAG(node, child);
            }
            lastWeight = childWeight;
        }

        return parentNode;
    }

    private void DestroyAllTiles(GameObject terrain)
    {
        foreach (var go in GameObject.FindGameObjectsWithTag("tile"))
        {
            go.SetActive(false);
        }

        for (int child = 0; child < terrain.transform.childCount; child++)
        {
            if (terrain.transform.GetChild(child).gameObject.tag == "tile")
            {
                terrain.transform.GetChild(child).gameObject.SetActive(false);
            }
        }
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

    private GameObject ReadInput(int layer)
    {
        foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            if (go.layer == layer)
            {
                return go;
            }
        }
        Debug.LogError("the scene is not properly setup! Please make sure, that all specified game objects are " +
                       "listed in the hierarchy.");

        return null;
    }

    private void CreatePatterns()
    {
        bool skip = false;
        foreach (var cell in inputCellList)
        {
            skip = false;
            for (int rotation = 0; rotation < HEXAGONAL_DIRECTIONS; rotation++)
            {
                if (skip) continue;
                List<PatternCell> pattern = MakePattern(tgs.CellGetNeighbours(cell), rotation);
                if (pattern.Count != 6)
                {
                    skip = true;
                    break;
                }

                // add pattern center on last position (pattern[6])
                PatternCell patternCell = new PatternCell();
                patternCell.cellID = cell;
                patternCell.tileID = tgs.cells[cell].tileID;
                pattern.Add(patternCell);

                patternList.Add(pattern);
            }
        }

        foreach (var cell in tgs.cells)
        {
            cell.possiblePatterns = new List<List<PatternCell>>(patternList);
        }
    }

    private List<PatternCell> MakePattern(List<Cell> cells, int rotation)
    {
        List<PatternCell> result = new List<PatternCell>();
        //foreach (var cell in cells)
        for (int i = 0; i < HEXAGONAL_DIRECTIONS; i++)
        {
            //TODO check for symmetry in tiles
            PatternCell patCell = new PatternCell();
            int cellID = tgs.CellGetIndex(cells[(i + rotation) % HEXAGONAL_DIRECTIONS]);
            patCell.cellID = cellID;
            patCell.tileID = tgs.cells[cellID].tileID;
            if (patCell.tileID != -1)
            {
                result.Add(patCell);
            }
            else if (!uncollapsedNeighbors.Contains(cellID))
            {
                uncollapsedNeighbors.Add(cellID);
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
        foreach (var neighborCell in uncollapsedNeighbors)
        {
            for (int i = 0; i < patternList.Count; i++)
            {
                if (!PatternFitsHere(neighborCell, patternList[i]))
                {
                    tgs.cells[neighborCell].possiblePatterns.Remove(patternList[i]);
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

        UpdateUncollapsedNeighbors(); //TODO make it recursive
    }

    private void Choose()
    {
        // TODO: find most constrained cell, instead of first uncollapsed cell
        if (uncollapsedNeighbors.Count == 0)
        {
            currentCell = -1;
            return;
        }
        int cell = uncollapsedNeighbors[0];
        uncollapsedNeighbors.RemoveAt(0);
        currentCell = cell;
    }

    private void Collapse()
    {
        if (currentCell == -1)
        {
            Debug.Log("no uncollapsed Cells left");
        }

        tgs.cells[currentCell].tileID = 1;


        // determine overlap of tgs.cells[currentCell].possiblePatterns with children of current biome node
        // determine current biome node
        Node currentBiomeNode = territoryNodes[tgs.CellGetTerritoryIndex(currentCell)];

        // fill biome tile list
        List<int> biomeTileIDs = new List<int>();
        for (int i = 0; i < currentBiomeNode.transform.childCount; i++)
        {
            biomeTileIDs.Add(GetTileID(currentBiomeNode.transform.GetChild(i).gameObject));
        }

        List<int> possibleTileIDs = new List<int>();
        foreach (var pattern in tgs.cells[currentCell].possiblePatterns)
        {
            if (biomeTileIDs.Contains(pattern[6].tileID)) {
                possibleTileIDs.Add(pattern[6].tileID);
            }
        }

        if (possibleTileIDs.Count <= 0)
        {
            Debug.Log("sheit");
            return;
        }
        int chosenID = possibleTileIDs[UnityEngine.Random.Range(0, possibleTileIDs.Count)];
        tgs.cells[currentCell].tileID = chosenID;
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
