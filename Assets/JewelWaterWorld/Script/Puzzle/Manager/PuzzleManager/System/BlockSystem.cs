using JWW_Map;
using System.Collections.Generic;
using UnityEngine;

namespace JWW_Puzzle
{
    public class BlockSystem : MonoBehaviour, IPuzzleSystem
    {
        [SerializeField] private GameObject _blockPrefab;

        private PoolSystem _poolSystem;
        private BlockController[,] _blocks;
        private List<BlockController> _activeBlocks = new List<BlockController>();

        public void Initialize(MapData data)
        {
            _poolSystem = PuzzleManager.Instance.GetSubSystem<PoolSystem>();

            ClearBoard();
            CreateBoard(data);
            ApplyBoardScale(data);
        }

        public void Deinitialize() => ClearBoard();

        #region 보드 생성
        public void CreateBoard(MapData data)
        {
            if (data.mapLayout == null) return;

            var mapLayout = data.mapLayout;
            _blocks = new BlockController[mapLayout.boardWidth, mapLayout.boardHeight];

            // 보드 중앙 정렬 오프셋
            Vector3 offset = new Vector3((mapLayout.boardWidth - 1) * 0.5f, (mapLayout.boardHeight - 1) * 0.5f, 0);

            foreach (var tile in mapLayout.tiles)
            {
                if (tile.itemData == null) continue;

                GameObject obj = _poolSystem.Spawn(_blockPrefab, transform);

                // 로컬 좌표로 배치
                obj.transform.localPosition = new Vector3(tile.position.x, tile.position.y, 0) - offset;
                obj.transform.localRotation = Quaternion.identity;

                if (obj.TryGetComponent<BlockController>(out var block))
                {
                    block.Initialize();
                    block.SetBlock(tile.position, tile.itemData, tile.subIndex);

                    _blocks[tile.position.x, tile.position.y] = block;
                    _activeBlocks.Add(block);
                }
            }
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

            // 가로/세로 중 더 좁은 쪽에 맞춰서 전체 스케일 결정
            float finalScale = Mathf.Min(scaleX, scaleY);

            // 부모의 스케일을 조절
            transform.localScale = new Vector3(finalScale, finalScale, 1f);
        }

        /// <summary>
        /// 보드 지우기
        /// </summary>
        private void ClearBoard()
        {
            if (_activeBlocks != null)
            {
                foreach (var block in _activeBlocks)
                {
                    block.Clear();
                    _poolSystem.DeSpawn(block.gameObject);
                }
                _activeBlocks.Clear();
            }
            _blocks = null;
            transform.localScale = Vector3.one;
        }
        #endregion  

        public BlockController GetBlock(int x, int y)
        {
            if (x < 0 || x >= _blocks.GetLength(0) || y < 0 || y >= _blocks.GetLength(1)) return null;
            return _blocks[x, y];
        }
    }
}