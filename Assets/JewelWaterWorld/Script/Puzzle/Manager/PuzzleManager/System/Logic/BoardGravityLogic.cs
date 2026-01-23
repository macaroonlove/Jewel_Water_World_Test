using JWW_Map;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace JWW_Puzzle
{
    public class BoardGravityLogic
    {
        private readonly BoardModel _board;
        private readonly MapLayoutTemplate _layout;
        private readonly Func<Vector2Int, BlockController> _spawnFunc;

        public BoardGravityLogic(BoardModel board, MapLayoutTemplate layout, Func<Vector2Int, BlockController> spawnFunc)
        {
            _board = board;
            _layout = layout;
            _spawnFunc = spawnFunc;
        }

        public List<(BlockController block, Vector2Int to)> CalculateDrops()
        {
            List<(BlockController, Vector2Int)> result = new();

            // 각 열(x) 별로 아래에서 위로 검사
            for (int x = 0; x < _board.width; x++)
            {
                for (int y = 0; y < _board.height; y++)
                {
                    // 현재 칸이 실제 타일이 존재하는 칸인지 확인
                    if (!_layout.IsContains(new Vector2Int(x, y))) continue;

                    // 현재 칸이 비어있다면, 위에 있는 블록을 찾아 가져옴
                    if (_board.Get(x, y) == null)
                    {
                        // 바로 위 칸부터 보드 끝까지 검색
                        for (int nextY = y + 1; nextY < _board.height; nextY++)
                        {
                            // 타일이 없는 칸은 건너뜀
                            if (!_layout.IsContains(new Vector2Int(x, nextY))) continue;

                            var aboveBlock = _board.Get(x, nextY);

                            // 위에 블록을 찾았다면
                            if (aboveBlock != null)
                            {
                                // 데이터 이동
                                _board.Clear(new Vector2Int(x, nextY));
                                _board.Set(new Vector2Int(x, y), aboveBlock);

                                // 결과 리스트에 추가
                                result.Add((aboveBlock, new Vector2Int(x, y)));

                                break;
                            }
                        }
                    }
                }
            }

            return result;
        }

        public int GetEntryY(int x)
        {
            for (int y = _board.height - 1; y >= 0; y--)
            {
                if (_layout.IsContains(new Vector2Int(x, y))) return y;
            }
            return -1;
        }

        public BlockController SpawnAtEntry(int x, int entryY, Vector2Int targetPos)
        {
            Vector2Int spawnPos = new Vector2Int(x, entryY + 1);
            var newBlock = _spawnFunc?.Invoke(spawnPos);
            if (newBlock != null)
            {
                _board.Set(targetPos, newBlock);
            }
            return newBlock;
        }
    }
}