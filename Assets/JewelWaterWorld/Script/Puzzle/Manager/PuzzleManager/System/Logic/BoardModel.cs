using UnityEngine;

namespace JWW_Puzzle
{
    /// <summary>
    /// 보드 데이터 관리
    /// </summary>
    public class BoardModel
    {
        private readonly BlockController[,] _blocks;

        public int width { get; }
        public int height { get; }

        public BoardModel(int width, int height)
        {
            this.width = width;
            this.height = height;

            _blocks = new BlockController[width, height];
        }

        public BlockController Get(int x, int y)
        {
            // 범위를 벗어나면 없음
            if (x < 0 || x >= width || y < 0 || y >= height) return null;

            return _blocks[x, y];
        }

        public BlockController Get(Vector2Int pos)
        {
            return Get(pos.x, pos.y);
        }

        public void Set(Vector2Int pos, BlockController block)
        {
            _blocks[pos.x, pos.y] = block;

            block?.UpdatePosition(pos);
        }

        public void Swap(Vector2Int a, Vector2Int b)
        {
            var temp = _blocks[a.x, a.y];
            _blocks[a.x, a.y] = _blocks[b.x, b.y];
            _blocks[b.x, b.y] = temp;

            _blocks[a.x, a.y]?.UpdatePosition(a);
            _blocks[b.x, b.y]?.UpdatePosition(b);
        }

        public void Clear(Vector2Int pos)
        {
            if (pos.x < 0 || pos.x >= width || pos.y < 0 || pos.y >= height) return;
            _blocks[pos.x, pos.y] = null;
        }
    }
}