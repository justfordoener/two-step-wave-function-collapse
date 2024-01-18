using System;
using System.Collections.Generic;
using System.Drawing;
using TGS;
using UnityEngine;
using UnityEngine.SceneManagement;

public struct Pattern
{
    public int center;
    public int topRight;
    public int right;
    public int bottomRight;
    public int bottomLeft;
    public int left;
    public int topLeft;

    public Pattern(int c, int tr, int r, int br, int bl, int l, int tl)
    {
        this.center = c;
        this.topRight = tr;
        this.right = r;
        this.bottomRight = br;
        this.bottomLeft = bl;
        this.left = l;
        this.topLeft = tl;
    }


    public Pattern(int c, List<int> neighborTiles)
    {
        this.center = c;
        this.topRight = neighborTiles[4];
        this.right = neighborTiles[2];
        this.bottomRight = neighborTiles[1];
        this.bottomLeft = neighborTiles[0];
        this.left = neighborTiles[3];
        this.topLeft = neighborTiles[5];
    }

    public bool IsFull()
    {
        if (center != -1
            && topRight != -1
            && right != -1
            && bottomRight != -1
            && bottomLeft != -1
            && left != -1
            && topLeft != -1
            )
        {
            return true;
        }
        return false;
    }

    public int getSide(int side)
    {
        switch (side)   // is is the listIndex from tgs.CellGetNeighbors
        {
            case 0: return center;
            case 1: return topRight;
            case 2: return right;
            case 3: return bottomRight;
            case 4: return bottomLeft;
            case 5: return left;
            case 6: return topLeft;
            default: return -1;
        }
    }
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

    public bool PatternMatchRotation(Pattern toMatch, out Pattern rotatedPattern)
    {
        Pattern rotated = new Pattern(this.center, this.topRight, this.right, this.bottomRight, this.bottomLeft, this.left, this.topLeft);
        for (int i = 0; i < 6; i++)
        {
            if (PatternMatch(toMatch))
            {
                rotatedPattern = rotated;
                return true;
            }
            RotateMeClockwise(out rotated);
        }
        rotatedPattern = rotated;
        return false;
    }

    public bool PatternMatchRotation(Pattern toMatch)
    {
        Pattern rotated = new Pattern(this.center, this.topRight, this.right, this.bottomRight, this.bottomLeft, this.left, this.topLeft);
        for (int i = 0; i < 6; i++)
        {
            if (PatternMatch(toMatch))
            {
                return true;
            }
            RotateMeClockwise(out rotated);
        }
        return false;
    }

    public void RotateMeClockwise(out Pattern rotatedPattern)
    {
        int oldTopRight = topRight;
        topRight = topLeft;
        topLeft = left;
        left = bottomLeft;
        bottomLeft = bottomRight;
        bottomRight = right;
        right = oldTopRight;
        rotatedPattern = new Pattern(this.center, this.topRight, this.right, this.bottomRight, this.bottomLeft, this.left, this.topLeft);
    }
}

[System.Serializable]
public struct LayerFields
{
    public int generatedTerrain;
    public int inputTerrain;
    public int DAG;
}


public class WFCGenerator : MonoBehaviour
{
    public const int                    HEXAGONAL_DIRECTIONS = 6;
    [SerializeField] Texture2D          cellStackTexture;
    [SerializeField] LayerFields        layers;
    [SerializeField] GameObject[]       tiles = null;    
    [SerializeField] int                repeats = 100;    
    [SerializeField] bool               debug = false;
    [SerializeField] int                startCell = 525;        //TODO: set to center of grid
    TerrainGridSystem                   tgs;
    bool[][][]                          adjacencyMatrices;
    bool[][]                            isAdjacentTo;
    int                                 currentCell;
    List<int>                           inputCells;
    Node[]                              territoryDAGs;
    List<Pattern>                       patterns;              
    List<int>                           tileIDs;                // according to GameObject[] tiles  
    List<int>                           stackCellIDs;


    void Start()
    {
        // Get a reference to Terrain Grid System's API
        Generate();
        DisplayCells(ReadInput(layers.generatedTerrain));
    }

    private void Update()
    {
        if (Input.GetKey(KeyCode.Space)) {
            Observe();
            Propagate();
            DisplayNewCell(ReadInput(layers.generatedTerrain));
        }

        if (Input.GetKeyDown(KeyCode.LeftControl))
        {
            Observe();
            Propagate();
            VisualizeStack();
            DisplayNewCell(ReadInput(layers.generatedTerrain));
        }
    }

    private void VisualizeStack()
    {
        foreach (var cellID in stackCellIDs)
        {
            tgs.CellFadeOut(cellID, UnityEngine.Color.green, 1);
        }
    }

    private void DisplayNewCell(GameObject terrain)
    {
        Cell cell = tgs.cells[currentCell]; 
        GameObject go = Instantiate(tiles[tileIDs.IndexOf(cell.tileID)], tgs.CellGetPosition(cell, true), Quaternion.identity);
        go.transform.SetParent(terrain.transform);
    }

    void Generate()
    {
        Init();
        Analyze();
        InitGrid();

        //TODO iterate over tgs.cells.size instead
        if (repeats > tgs.cells.Count) repeats = tgs.cells.Count;
        for (int i = 0; i < repeats; i++)
        {
            Observe();
            Propagate();
        }
        return;
    }

    // TODO: embedd this in the chunk system to only display cells inside render distance
    void DisplayCells(GameObject terrain)
    {
        foreach (var cell in tgs.cells)
        {
            if (cell.tileID != -1)
            {
                GameObject go = Instantiate(tiles[tileIDs.IndexOf(cell.tileID)], tgs.CellGetPosition(cell, true), Quaternion.identity);
                go.transform.SetParent(terrain.transform);
            }
        }
    }


    private void Init()
    {
        tgs                     = TerrainGridSystem.instance;
        tgs.canvasTexture       = cellStackTexture;
        tileIDs                 = InitTileIDs();
        patterns                = new List<Pattern>();
        inputCells              = new List<int>();
        stackCellIDs            = new List<int>();
        territoryDAGs           = new Node[tgs.territories.Count];
    }

    private List<int> InitTileIDs()
    {
        List<int> list = new List<int>();
        foreach (var go in tiles)
        {
            list.Add(GetTileID(go));
        }
        return list;
    }


    private void Analyze()
    {
        LinkInputMapToGrid(ReadInput(layers.inputTerrain));

        LinkDAGToTerritories(ReadInput(layers.DAG));

        CreatePatterns();

        CalculateAdjacencyMatrices();

        CleanUpGrid(ReadInput(layers.inputTerrain));

        DebugAnalyzeStep();
    }

    private void LinkInputMapToGrid(GameObject terrain)
    {
        if (terrain == null) return;
        for (int child = 0; child < terrain.transform.childCount; child++)
        {
            Transform tile = terrain.transform.GetChild(child);
            int tileID = GetTileID(tile.gameObject);
            if (tileID == -1) continue;
            int cellID = tgs.CellGetIndex(tgs.CellGetAtPosition(tile.position, true));
            inputCells.Add(cellID);
            tgs.cells[cellID].tileID = tileID;
        }

        if (inputCells == null || inputCells.Count == 0)
        {
            Debug.LogError("we're missing an input!");
            return;
        }
    }

    private void LinkDAGToTerritories(GameObject dag)
    {
        // TODO: check if DAG is valid

        // fill TerritoryNodes
        for (int i = 0; i < tgs.territories.Count; i++)
        {
            Node root = dag.GetComponent<Node>();
            territoryDAGs[i] = FillDAG(root, dag);
            Debug.Log(territoryDAGs[i].biome);
        }
    }
    // recursive function that returns a node with lowest level of abstraction.
    // selection is random and based on weights.
    private Node FillDAG(Node parentNode, GameObject dag)
    {
        // if node is lowest abstraction (has only tiles as children, no nodes): return it
        if (parentNode.isLowestAbstraction)
        {
            return parentNode;
        }

        // else: go deeper
        float rng = UnityEngine.Random.Range(0.0f, 1.0f);
        float lastWeight = 0.0f;
        for (int i = 0; i < dag.transform.childCount; i++)
        {
            GameObject child = dag.transform.GetChild(i).gameObject;
            float childWeight = child.GetComponent<Node>().weight + lastWeight;
            if (rng < childWeight)
            {
                Node node = child.GetComponent<Node>();
                return FillDAG(node, child);
            }
            lastWeight = childWeight;
        }

        // shouldn't happen
        Debug.LogError("nodes aren't properly setup!");
        return parentNode;
    }

    private void CreatePatterns()
    {
        foreach (var cell in inputCells)
        {
            Pattern pattern;
            if (MakePattern(cell, out pattern))
            {
                // TODO(?): check whether this pattern is already in patterns
                patterns.Add(pattern);
            }
        }
    }

    private void CalculateAdjacencyMatrices()
    {



        int n = tileIDs.Count;
        adjacencyMatrices = CreateJaggedArray<bool[][][]>(6, n, n);
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
            {
                adjacencyMatrices[0][i][j] = CheckAdjacency(tileIDs[i], tileIDs[j], 1);//bottom left      -> tr
                adjacencyMatrices[1][i][j] = CheckAdjacency(tileIDs[i], tileIDs[j], 2);//bottom right     -> r
                adjacencyMatrices[2][i][j] = CheckAdjacency(tileIDs[i], tileIDs[j], 3);//right            -> br
                adjacencyMatrices[3][i][j] = CheckAdjacency(tileIDs[i], tileIDs[j], 4);//left             -> bl
                adjacencyMatrices[4][i][j] = CheckAdjacency(tileIDs[i], tileIDs[j], 5);//top right        -> l
                adjacencyMatrices[5][i][j] = CheckAdjacency(tileIDs[i], tileIDs[j], 6);//top left         -> tl
            }
        }
    }
    // is there any pattern, where <neighborTile> is on <cellSide> of a pattern with <centerTile>?
    private bool CheckAdjacency(int centerTileID, int neighborTileID, int cellSide)
    {
        foreach (var pattern in patterns)
        {
            if (pattern.getSide(cellSide) == neighborTileID && pattern.center == centerTileID)
            {
                return true;
            }
        }
        return false;
    }

    private void CleanUpGrid(GameObject terrain)
    {
        // remove randomly placed tiles that don't belong to any terrain
        foreach (var go in GameObject.FindGameObjectsWithTag("tile"))
        {
            go.SetActive(false);
        }

        // remove all tiles of current terrain 
        for (int child = 0; child < terrain.transform.childCount; child++)
        {
            if (terrain.transform.GetChild(child).gameObject.tag == "tile")
            {
                terrain.transform.GetChild(child).gameObject.SetActive(false);
            }
        }

        // reset all cells tileID
        foreach (var cell in tgs.cells)
        {
            cell.possiblePatterns = new List<Pattern>(patterns);
            cell.tileID = -1;
        }
    }


    private void InitGrid()
    {
        stackCellIDs.Clear();
        stackCellIDs.Add(startCell);
        foreach (var cell in tgs.cells)
        {
            cell.possiblePatterns = patterns;
        }
    }

    private void Observe()
    {
        Choose();

        Collapse();

        PopStack();
    }

    private void Choose()
    {
        // return if stack is empty
        if (stackCellIDs.Count == 0)
        {
            currentCell = -1;
            Debug.Log("stack is empty");
            return; 
        }

        // TODO: find most constrained cell, instead of first uncollapsed cell
        for(int i = 0; i < stackCellIDs.Count; i++)
        {
            if (tgs.cells[stackCellIDs[i]].tileID == -1)
            {
                currentCell = stackCellIDs[0];
                break;
            }
            stackCellIDs.RemoveAt(i);
        }     
    }

    private void Collapse()
    {
        if (currentCell == -1)
        {
            Debug.Log("no uncollapsed Cells left");
            return;
        }

        // TODO: outsource this
        // determine overlap of tgs.cells[currentCell].possiblePatterns with children of current biome node
        // 1. determine current biome node
        Node currentBiomeNode = territoryDAGs[tgs.CellGetTerritoryIndex(currentCell)];

        // 2. fill biome tile list
        List<int> biomeTileIDs = new List<int>();
        for (int i = 0; i < currentBiomeNode.transform.childCount; i++)
        {
            biomeTileIDs.Add(GetTileID(currentBiomeNode.transform.GetChild(i).gameObject));
        }

        // 3. overlap cell's possibleTileIDs with biomeTileIDs
        List<int> possibleTileIDs = new List<int>();
        foreach (var pattern in tgs.cells[currentCell].possiblePatterns)
        {
            if (biomeTileIDs.Contains(pattern.center))
            {
                possibleTileIDs.Add(pattern.center);
            }
        }

        string line = "possible tiles: ";
        foreach (var tile in possibleTileIDs)
        {
            line += tile.ToString() + ",";
        }
        Debug.Log(line);

        // set current cells tileID (if possible)
        if (possibleTileIDs.Count <= 0)
        {
            Debug.LogError("current Cell has no possible tiles");
            tgs.cells[currentCell].tileID = biomeTileIDs[currentCell % biomeTileIDs.Count];
            return;
        }
        tgs.cells[currentCell].tileID = possibleTileIDs[UnityEngine.Random.Range(0, possibleTileIDs.Count)];
        Debug.Log("tile placed: " + tgs.cells[currentCell].tileID.ToString() + " on current cell: " + currentCell.ToString());
    }


    private void Propagate()
    {
        AddNewNeighbours();

        UpdateUncollapsedNeighboursPatterns(); //TODO make it recursive
    }

    private void AddNewNeighbours()
    {
        foreach (var neighborCell in tgs.CellGetNeighbours(tgs.cells[currentCell]))
        {
            int neighborID = tgs.CellGetIndex(neighborCell);
            if (!stackCellIDs.Contains(neighborID) && tgs.cells[neighborID].tileID == -1)
            {
                stackCellIDs.Add(neighborID);
            }
        }
    }

    private void UpdateUncollapsedNeighboursPatterns()
    {
        int currentCellTileID = tgs.cells[currentCell].tileID;

        // get uncollapsed neighbours of current cell
        List<int> neighbourCellIDs = new List<int>();
        foreach (var neighbourCell in tgs.CellGetNeighbours(tgs.cells[currentCell]))
        {
            if (neighbourCell.tileID == -1)
            {
                neighbourCellIDs.Add(neighbourCell.index);
            }
        }

        // update their possible patterns
        foreach (var neighbourCellID in neighbourCellIDs)
        {
            List<Pattern> neighborPossiblePatterns = tgs.cells[neighbourCellID].possiblePatterns;
            for (int i = 0; i < neighborPossiblePatterns.Count; i++)
            {
                if (!CheckAdjacencyAB(currentCellTileID, neighborPossiblePatterns[i].center))
                {
                    tgs.cells[neighbourCellID].possiblePatterns.Remove(patterns[i]);
                }
            }
        }
        Debug.Log("cell stack count: " + stackCellIDs.Count);
        string stacktiles = "stack tile IDs: ";
        for (var i = 0; i < stackCellIDs.Count; i++)
        {
            stacktiles += tgs.cells[stackCellIDs[i]].tileID.ToString();
        }
        Debug.Log(stacktiles);
    }

    private void PopStack()
    {
        stackCellIDs.Remove(currentCell);
    }

    private bool CheckAdjacencyAB(int tileA, int tileB)
    {
        for (int i = 0; i < adjacencyMatrices.Length; i++)
        {
            if (adjacencyMatrices[i][tileIDs.IndexOf(tileA)][tileIDs.IndexOf(tileB)])
            {
                return true;
            }
        }
        return false;
    }

    private bool MakePattern(int cellID, out Pattern result)
    {
        List<int> neighbors = new List<int>();
        foreach (var cell in tgs.CellGetNeighbours(cellID)) //TODO write custom get neighbors function that checks whether cell actually has 6 neighbors
        {
            neighbors.Add(tgs.CellGetIndex(cell));
        }
        if (neighbors.Count < 6)
        {
            result = new Pattern();
            return false;
        }
        int center  = tgs.cells[cellID].tileID;
        int bl      = tgs.cells[neighbors[0]].tileID;
        int br      = tgs.cells[neighbors[1]].tileID;
        int r       = tgs.cells[neighbors[2]].tileID;
        int l       = tgs.cells[neighbors[3]].tileID;
        int tr      = tgs.cells[neighbors[4]].tileID;
        int tl      = tgs.cells[neighbors[5]].tileID;
        result      = new Pattern(center, tr, r, br, bl, l, tl);
        if (result.IsFull())
        {
            return true;
        }
        return false;
    }

    private bool GetAllNeighbours(out List<int> neighbours)
    {

        neighbours = new List<int>();
        return false;
    }
    
    private int GetTileID(GameObject gameObject)
    {
        try
        {
            return int.Parse(gameObject.name.Split('_')[1].Split(' ')[0]);
        }
        catch
        {
            Debug.LogError("Error! Prefab naming convention is broken!" + gameObject.name);
            return 0;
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
    private void DebugAnalyzeStep()
    {
        if (!debug) { return; }

        // pattern
        foreach (var pattern in patterns)
        {
            /*
            Debug.Log(pattern[0].cellID + " tile: " + pattern[0].tileID);   //bottom left
            Debug.Log(pattern[1].cellID + " tile: " + pattern[1].tileID);   //bottom right
            Debug.Log(pattern[2].cellID + " tile: " + pattern[2].tileID);   //right
            Debug.Log(pattern[3].cellID + " tile: " + pattern[3].tileID);   //left
            Debug.Log(pattern[4].cellID + " tile: " + pattern[4].tileID);   //top right
            Debug.Log(pattern[5].cellID + " tile: " + pattern[5].tileID);   //top left
            Debug.Log(pattern[6].cellID + " tile: " + pattern[6].tileID);   //center
            Debug.Log(" ");
            */
        }

        // matrices
        for (int i = 0; i < adjacencyMatrices.Length; i++)
        {
            for (int k = 0; k < tileIDs.Count; k++)
            {
                for (int l = 0; l < tileIDs.Count; l++)
                {
                    Debug.Log("Matrix " + i + k + l + ": " + adjacencyMatrices[i][k][l]);
                }
            }
            Debug.Log(" ");
        }

        // possible patterns
        foreach (var n in stackCellIDs)
        {
            Debug.Log("pattern count of " + n + ": " + tgs.cells[n].possiblePatterns.Count);
        }
    }
}
