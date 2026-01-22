using JWW_Map;
using UnityEngine;

namespace JWW_Puzzle
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class BlockController : MonoBehaviour
    {
        public Vector2Int pos { get; private set; }
        public BoardItemData data { get; private set; }
        public int colorIndex { get; private set; }

        private SpriteRenderer _spriteRenderer;

        public void Initialize()
        {
            if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        public void SetBlock(Vector2Int pos, BoardItemData data, int colorIndex)
        {
            this.pos = pos;
            this.data = data;
            this.colorIndex = colorIndex;

            if (data != null)
            {
                _spriteRenderer.sprite = data.GetIcon(colorIndex);
                _spriteRenderer.sortingLayerName = "Puzzle";
                _spriteRenderer.sortingOrder = 1;
            }
            else
            {
                _spriteRenderer.sprite = null;
            }

            gameObject.name = $"Block_{pos.x}_{pos.y} ({data?.name})";
        }

        /// <summary>
        /// 블록 논리 좌표 갱신
        /// </summary>
        public void UpdatePosition(Vector2Int newPos)
        {
            this.pos = newPos;
        }

        public void Clear()
        {
            data = null;
            if (_spriteRenderer != null) _spriteRenderer.sprite = null;
        }
    }
}
