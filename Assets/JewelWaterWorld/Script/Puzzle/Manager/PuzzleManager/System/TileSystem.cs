using JWW_Map;
using System.Collections.Generic;
using UnityEngine;

namespace JWW_Puzzle
{
    public class TileSystem : MonoBehaviour, IPuzzleSystem
    {
        [Header("Tile")]
        [SerializeField] private Sprite[] _sprites;
        [SerializeField] private GameObject _tilePrefab;

        private PoolSystem _poolSystem;
        private List<TileController> _tiles = new List<TileController>();

        public void Initialize(MapData data)
        {
            _poolSystem = PuzzleManager.Instance.GetSubSystem<PoolSystem>();

            ClearBoard();
            GenerateBackground(data);
            ApplyBoardScale(data);
        }

        public void Deinitialize() => ClearBoard();

        #region 타일 생성
        private void GenerateBackground(MapData data)
        {
            MapLayoutTemplate layout = data.mapLayout;

            // 중앙정렬 Offset
            Vector3 offset = new Vector3((layout.boardWidth - 1) * 0.5f, (layout.boardHeight - 1) * 0.5f, 0);

            foreach (var tile in layout.tiles)
            {
                Vector2Int pos = tile.position;
                Vector3 worldPos = new Vector3(pos.x, pos.y, 0) - offset;

                GameObject obj = _poolSystem.Spawn(_tilePrefab, transform);
                obj.transform.localPosition = worldPos;
                obj.name = $"Slot_{pos.x}_{pos.y}";

                if (obj.TryGetComponent<TileController>(out var controller))
                {
                    controller.Initialize(pos);

                    var (sprite, rotation) = GetTileState(pos, layout);
                    bool isDark = (pos.x + pos.y) % 2 == 0;
                    Color tileColor = isDark ? new Color(0.8f, 0.8f, 0.8f, 1f) : Color.white;

                    controller.Show(sprite, rotation, tileColor);
                    _tiles.Add(controller);
                }
            }
        }

        private (Sprite sprite, float rotation) GetTileState(Vector2Int pos, MapLayoutTemplate layout)
        {
            bool u = layout.IsContains(new Vector2Int(pos.x, pos.y + 1));
            bool d = layout.IsContains(new Vector2Int(pos.x, pos.y - 1));
            bool l = layout.IsContains(new Vector2Int(pos.x - 1, pos.y));
            bool r = layout.IsContains(new Vector2Int(pos.x + 1, pos.y));

            int neighborCount = (u ? 1 : 0) + (d ? 1 : 0) + (l ? 1 : 0) + (r ? 1 : 0);

            // 4면이 비어있을 때 (섬)
            if (neighborCount == 0) return (_sprites[10], 0);

            // 3면이 비어있을 때 > 9번 이미지 회전
            if (neighborCount == 1)
            {
                if (d) return (_sprites[9], 0f);   // 아래만 막힘
                if (u) return (_sprites[9], 180f); // 위만 막힘
                if (l) return (_sprites[9], -90f); // 왼쪽만 막힘
                if (r) return (_sprites[9], 90f);  // 오른쪽만 막힘
            }

            // 사방이 다 막혀있으면 중앙 타일
            if (u && d && l && r) return (_sprites[4], 0);

            // 2면이 비어있을 때 (모서리)
            if (!u && !l) return (_sprites[0], 0); // 좌상
            if (!u && !r) return (_sprites[2], 0); // 우상
            if (!d && !l) return (_sprites[6], 0); // 좌하
            if (!d && !r) return (_sprites[8], 0); // 우하

            // 1면이 비어있을 때 (변)
            if (!u) return (_sprites[1], 0); // 상
            if (!d) return (_sprites[7], 0); // 하
            if (!l) return (_sprites[3], 0); // 좌
            if (!r) return (_sprites[5], 0); // 우

            return (_sprites[4], 0);
        }
        #endregion

        #region 보드 설정
        /// <summary>
        /// 보드 크기 설정
        /// </summary>
        private void ApplyBoardScale(MapData data)
        {
            MapLayoutTemplate layout = data.mapLayout;

            // 카메라가 현재 보고 있는 높이/너비 (유닛 단위)
            float camHeight = Camera.main.orthographicSize * 2f;
            float camWidth = camHeight * Camera.main.aspect;

            // 화면에 꽉 차지 않도록 약간의 Padding 주기
            float padding = 0.98f;
            float maxAvailableWidth = camWidth * padding;
            float maxAvailableHeight = camHeight * padding;

            // 맵의 칸 수에 따라 타일 한 칸이 가질 수 있는 최대 크기 계산
            float scaleX = maxAvailableWidth / layout.boardWidth;
            float scaleY = maxAvailableHeight / layout.boardHeight;

            // 가로/세로 중 더 좁은 쪽에 맞춰서 전체 스케일 결정 (정사각형 유지)
            float finalScale = Mathf.Min(scaleX, scaleY);

            // 부모의 스케일을 조절 (이제 자식 타일들은 자동으로 이 크기에 맞춰짐)
            transform.localScale = new Vector3(finalScale, finalScale, 1f);
        }

        /// <summary>
        /// 보드 지우기
        /// </summary>
        private void ClearBoard()
        {
            // 타일 반환
            foreach (var tile in _tiles) _poolSystem.DeSpawn(tile.gameObject);
            _tiles.Clear();

            // 크기 복구
            transform.localScale = Vector3.one;
        }
        #endregion
    }
}