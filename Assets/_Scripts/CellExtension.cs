using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TGS
{    public enum CELL_SIDE_POINTY_TOP
    {
        UP_LEFT,
        UP_RIGHT,
        DOWN_LEFT,
        DOWN_RIGHT,
        RIGHT,
        LEFT
    }

    public partial class Cell : AdminEntity
    {
        public int tileID;
    }
}
