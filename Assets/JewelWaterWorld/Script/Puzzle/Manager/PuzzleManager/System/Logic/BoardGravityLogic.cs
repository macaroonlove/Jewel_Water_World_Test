using JWW_Map;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace JWW_Puzzle
{
    public class BoardGravityLogic
    {
        private readonly BoardModel _board;
        private readonly MapLayoutTemplate _layout;
        private readonly Func<Vector2Int, BlockController> _spawnFunc;

        private Dictionary<Vector2Int, MapTileData> _tileDataMap;

        public BoardGravityLogic(BoardModel board, MapLayoutTemplate layout, Func<Vector2Int, BlockController> spawnFunc)
        {
            _board = board;
            _layout = layout;
            _spawnFunc = spawnFunc;

            _tileDataMap = layout.tiles.ToDictionary(t => t.position);
        }

        public List<(BlockController block, Vector2Int to)> CalculateDrops()
        {
            List<(BlockController, Vector2Int)> result = new();

            // 아래쪽 타일부터 검사하여 중력 방향으로 순차 이동 유도
            var sortedTiles = _layout.tiles.OrderBy(t => t.position.y).ToList();

            foreach (var tile in sortedTiles)
            {
                // 현재 타일이 비어있어야 누군가 들어올 수 있음
                if (_board.Get(tile.position) != null) continue;

                var sourceTile = _layout.tiles.Find(t => t.position + t.nextDirection == tile.position);

                if (sourceTile != null)
                {
                    var blockToMove = _board.Get(sourceTile.position);

                    // 상류에 블록이 있다면 내 위치로 이동
                    if (blockToMove != null)
                    {
                        _board.Clear(sourceTile.position);
                        _board.Set(tile.position, blockToMove);
                        result.Add((blockToMove, tile.position));
                    }
                }
            }
            return result;
        }

        public List<BlockController> RefillFlowStarts()
        {
            List<BlockController> result = new List<BlockController>();

            foreach (var tile in _layout.tiles)
            {
                // 이미 블록이 차 있으면 패스
                if (_board.Get(tile.position) != null) continue;

                // 맵 밖(Empty Space) 좌표를 찾아냅니다.
                Vector2Int spawnOrigin = GetIncomingSource(tile.position);

                if (spawnOrigin != Vector2Int.one * -999)
                {
                    var newBlock = _spawnFunc?.Invoke(spawnOrigin);

                    if (newBlock != null)
                    {
                        _board.Set(tile.position, newBlock);
                        result.Add(newBlock);
                    }
                }
            }
            return result;
        }

        private Vector2Int GetIncomingSource(Vector2Int pos)
        {
            // 상하좌우 4방향
            Vector2Int[] neighbors = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

            foreach (var dir in neighbors)
            {
                Vector2Int checkPos = pos + dir;

                // 내 옆 칸이 맵 레이아웃에 포함되지 않는 빈 공간 이라면
                if (!_layout.IsContains(checkPos))
                {
                    return checkPos; 
                }
            }

            // 주변이 모두 맵 타일로 꽉 차 있다면 내부 타일이므로 생성하지 않음
            return Vector2Int.one * -999;
        }
    }
}