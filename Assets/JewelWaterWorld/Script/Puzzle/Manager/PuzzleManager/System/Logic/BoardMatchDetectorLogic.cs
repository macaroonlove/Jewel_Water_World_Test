using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace JWW_Puzzle
{
    public class BoardMatchDetectorLogic
    {
        private readonly BoardModel _board;

        public BoardMatchDetectorLogic(BoardModel board)
        {
            _board = board;
        }

        public MatchInfo Check(BlockController start)
        {
            MatchInfo info = new MatchInfo
            {
                matchedBlocks = new List<BlockController>(),
                type = MatchInfo.MatchType.None,
                originPos = start != null ? start.pos : Vector2Int.zero
            };

            if (start == null) return info;

            // 가로, 세로 라인 각각 구하기
            var hor = GetLine(start, Vector2Int.right);
            var ver = GetLine(start, Vector2Int.up);

            bool isHorMatch = hor.Count >= 3;
            bool isVerMatch = ver.Count >= 3;


            // 특수 블록 판정
            // [무지개 보석] 5개 이상 한 줄
            if (hor.Count >= 5 || ver.Count >= 5)
            {
                info.type = MatchInfo.MatchType.Rainbow;
                info.matchedBlocks = (hor.Count >= 5 ? hor : ver).Distinct().ToList();
                return info;
            }

            // [폭탄 / X 보석] T자 또는 L자 판정 (가로 세로 동시 발생)
            if (isHorMatch && isVerMatch)
            {
                var combined = hor.Union(ver).ToList();
                info.matchedBlocks = combined;

                // 교차점(start)이 라인의 끝부분인지 중간인지 확인
                bool isHorEnd = (hor.Min(b => b.pos.x) == start.pos.x || hor.Max(b => b.pos.x) == start.pos.x);
                bool isVerEnd = (ver.Min(b => b.pos.y) == start.pos.y || ver.Max(b => b.pos.y) == start.pos.y);

                // 가로도 끝이고 세로도 끝이면 'L'자
                if (isHorEnd && isVerEnd)
                {
                    info.type = MatchInfo.MatchType.Bomb;
                }
                else
                {
                    info.type = MatchInfo.MatchType.XShape;
                }
                return info;
            }

            // [라인 보석] 4개 한 줄
            if (hor.Count == 4)
            {
                info.type = MatchInfo.MatchType.LineHorizontal; // 가로 4개
                info.matchedBlocks = hor;
                return info;
            }
            if (ver.Count == 4)
            {
                info.type = MatchInfo.MatchType.LineVertical; // 세로 4개
                info.matchedBlocks = ver;
                return info;
            }

            // [가오리 보석] 2x2 사각형
            if (CheckSquare(start, out var square))
            {
                info.type = MatchInfo.MatchType.Square2x2;
                info.matchedBlocks = square;
                return info;
            }

            // [일반 매치] 3개
            if (isHorMatch)
            {
                info.type = MatchInfo.MatchType.Match3;
                info.matchedBlocks = hor;
                return info;
            }
            if (isVerMatch)
            {
                info.type = MatchInfo.MatchType.Match3;
                info.matchedBlocks = ver;
                return info;
            }

            return info;
        }

        private List<BlockController> GetLine(BlockController start, Vector2Int dir)
        {
            List<BlockController> result = new() { start };
            int color = start.colorIndex;

            // 양방향 검사
            CheckDir(dir);
            CheckDir(-dir);

            void CheckDir(Vector2Int moveDir)
            {
                Vector2Int currentPos = start.pos + moveDir;
                while (true)
                {
                    var b = _board.Get(currentPos.x, currentPos.y);
                    if (b != null && b.colorIndex == color)
                    {
                        result.Add(b);
                        currentPos += moveDir;
                    }
                    else break;
                }
            }

            return result;
        }

        private bool CheckSquare(BlockController b, out List<BlockController> blocks)
        {
            blocks = new();
            int x = b.pos.x;
            int y = b.pos.y;
            int c = b.colorIndex;

            // 2x2는 현재 블록을 기준으로 4가지 방향의 사각형이 가능함
            Vector2Int[] offsets = { new(1, 1), new(-1, 1), new(1, -1), new(-1, -1) };

            foreach (var offset in offsets)
            {
                var b2 = _board.Get(x + offset.x, y);
                var b3 = _board.Get(x, y + offset.y);
                var b4 = _board.Get(x + offset.x, y + offset.y);

                if (b2?.colorIndex == c && b3?.colorIndex == c && b4?.colorIndex == c)
                {
                    blocks = new List<BlockController> { b, b2, b3, b4 };
                    return true;
                }
            }
            return false;
        }
    }
}