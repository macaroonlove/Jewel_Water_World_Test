using System.Collections.Generic;
using UnityEngine;

namespace FrameWork
{
    [CreateAssetMenu(menuName = "Templates/TileRange", fileName = "TileRange", order = 0)]
    public class TileRangeTemplate : ScriptableObject
    {
        [SerializeField] private int _boardWidth;
        [SerializeField] private int _boardHeight;

        [SerializeField] private List<Vector2Int> _range = new List<Vector2Int>();

        public int boardWidth => _boardWidth;
        public int boardHeight => _boardHeight;
        public IReadOnlyList<Vector2Int> range => _range;

        public void Toggle(int x, int y)
        {
            Vector2Int target = new Vector2Int(x, y);

            if (IsContains(target)) _range.Remove(target);
            else
            {
                _range.Add(target);
                _range.Sort((a, b) =>
                {
                    if (a.y != b.y) return a.y.CompareTo(b.y);
                    return a.x.CompareTo(b.x);
                });
            }

#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        public bool IsContains(Vector2Int vec)
        {
            return _range.Exists(item => item.x == vec.x && item.y == vec.y);
        }
    }
}