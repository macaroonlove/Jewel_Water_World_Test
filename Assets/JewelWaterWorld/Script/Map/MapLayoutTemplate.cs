using System;
using System.Collections.Generic;
using UnityEngine;

namespace JWW_Map
{
    [Serializable]
    public enum FlowPointType { None, Start, Waypoint, End }

    [Serializable]
    public class MapTileData
    {
        public Vector2Int position;
        public BoardItemData itemData;
        public int subIndex;

        public FlowPointType flowPointType = FlowPointType.None;
        public int flowGroup = 0;
        public int flowIndex;
        public Vector2Int nextDirection = Vector2Int.zero;
        public bool isBaked = false;

        public MapTileData(Vector2Int pos, BoardItemData item, int sub = 0)
        {
            position = pos;
            itemData = item;
            subIndex = sub;
        }
    }

    [CreateAssetMenu(menuName = "JWW/Map Layout", fileName = "NewMapLayout")]
    public class MapLayoutTemplate : ScriptableObject
    {
        [field: SerializeField] public int boardWidth { get; private set; } = 9;
        [field: SerializeField] public int boardHeight { get; private set; } = 9;

        // 팔레트에 등록할 아이템들
        [field: SerializeField] public List<BoardItemData> palette { get; private set; } = new List<BoardItemData>();

        // 실제 맵에 배치된 타일 정보
        [field: SerializeField] public List<MapTileData> tiles { get; private set; } = new List<MapTileData>();

        public MapTileData GetTile(int x, int y)
        {
            return tiles.Find(t => t.position.x == x && t.position.y == y);
        }

        public MapTileData GetTile(Vector2Int pos)
        {
            return GetTile(pos.x, pos.y);
        }

        /// <summary>
        /// 맵 생성용
        /// </summary>
        public void SetTile(int x, int y)
        {
            var existing = GetTile(x, y);

            if (existing != null) tiles.Remove(existing);
            else tiles.Add(new MapTileData(new Vector2Int(x, y), null));

#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        /// <summary>
        /// 배치용
        /// </summary>
        public void SetFormation(int x, int y, BoardItemData item, int colorIndex = 0)
        {
            var existing = GetTile(x, y);
            if (existing == null) return;

            // 전달받은 데이터 그대로 할당 (순환 로직 제거)
            existing.itemData = item;
            existing.subIndex = (item == null) ? 0 : colorIndex;

#if UNITY_EDITOR
            UnityEditor.EditorUtility.SetDirty(this);
#endif
        }

        public bool IsContains(Vector2Int vec)
        {
            return tiles.Exists(item => item.position.x == vec.x && item.position.y == vec.y);
        }
    }

    public class MapLayoutAttribute : PropertyAttribute { }
}