using UnityEngine;

namespace JWW_Puzzle
{
    [RequireComponent(typeof(SpriteRenderer))]
    public class TileController : MonoBehaviour
    {
        public Vector2Int pos { get; private set; }
        private SpriteRenderer _spriteRenderer;

        public void Initialize(Vector2Int pos)
        {
            this.pos = pos;
            _spriteRenderer = GetComponent<SpriteRenderer>();
        }

        public void Show(Sprite sprite, float rotation, Color color)
        {
            _spriteRenderer.sprite = sprite;
            transform.localRotation = Quaternion.Euler(0, 0, rotation);
            _spriteRenderer.color = color;

            _spriteRenderer.sortingLayerName = "Puzzle";
            _spriteRenderer.sortingOrder = 0;
        }
    }
}