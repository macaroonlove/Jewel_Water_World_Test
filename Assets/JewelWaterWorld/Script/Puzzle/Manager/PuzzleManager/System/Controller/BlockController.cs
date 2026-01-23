using DG.Tweening;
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
        private Tween _moveTween;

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

        public void Clear()
        {
            _moveTween?.Kill();
            transform.DOKill();
            data = null;
            if (_spriteRenderer != null) _spriteRenderer.sprite = null;
        }

        public void UpdatePosition(Vector2Int newPos)
        {
            this.pos = newPos;

            gameObject.name = $"Block_{pos.x}_{pos.y} ({data?.name})";
        }
    }
}