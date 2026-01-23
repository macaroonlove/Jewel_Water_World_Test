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
                type = MatchInfo.MatchType.None
            };

            if (start == null) return info;

            if (CheckSquare(start, out var square))
            {
                info.matchedBlocks = square;
                info.type = MatchInfo.MatchType.Square2x2;
                return info;
            }

            var hor = GetLine(start, Vector2Int.right);
            var ver = GetLine(start, Vector2Int.up);

            if (hor.Count >= 3) info.matchedBlocks.AddRange(hor);
            if (ver.Count >= 3) info.matchedBlocks.AddRange(ver);

            int count = info.matchedBlocks.Distinct().Count();

            if (count >= 5) info.type = MatchInfo.MatchType.Match5;
            else if (count == 4) info.type = MatchInfo.MatchType.Match4;
            else if (count == 3) info.type = MatchInfo.MatchType.Match3;

            info.matchedBlocks = info.matchedBlocks.Distinct().ToList();
            return info;
        }

        /// <summary>
        /// 라인을 기준으로 연속된 블록 반환
        /// </summary>
        private List<BlockController> GetLine(BlockController start, Vector2Int dir)
        {
            List<BlockController> result = new() { start };
            int color = start.colorIndex;

            Vector2Int pos = start.pos + dir;
            CheckLine(dir);

            pos = start.pos - dir;
            CheckLine(-dir);

            void CheckLine(Vector2Int dir)
            {
                while (true)
                {
                    var b = _board.Get(pos.x, pos.y);
                    if (b != null && b.colorIndex == color)
                    {
                        result.Add(b);
                        pos += dir;
                    }
                    else break;
                }
            }

            return result;
        }

        /// <summary>
        /// 2x2 사각형을 기준으로 연속된 블록 반환
        /// </summary>
        private bool CheckSquare(BlockController b, out List<BlockController> blocks)
        {
            blocks = new();
            int x = b.pos.x;
            int y = b.pos.y;
            int c = b.colorIndex;

            Vector2Int[] quads = { new(1, 1), new(-1, 1), new(1, -1), new(-1, -1) };

            foreach (var quad in quads)
            {
                var b2 = _board.Get(x + quad.x, y);
                var b3 = _board.Get(x, y + quad.y);
                var b4 = _board.Get(x + quad.x, y + quad.y);

                if (b2?.colorIndex == c && b3?.colorIndex == c && b4?.colorIndex == c)
                {
                    blocks.AddRange(new[] { b, b2, b3, b4 });
                    return true;
                }
            }
            return false;
        }
    }
}