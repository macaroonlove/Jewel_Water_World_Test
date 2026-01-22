using FrameWork;
using FrameWork.Editor;
using System;
using UnityEngine;

namespace JWW_Puzzle
{
    [Serializable]
    public class MapData
    {
        public string stageName;
        public int colorCount;

        [TileRange] public TileRangeTemplate mapLayout;

        // TODO: 장애물 타입을 리스트로 추가하기
    }
}