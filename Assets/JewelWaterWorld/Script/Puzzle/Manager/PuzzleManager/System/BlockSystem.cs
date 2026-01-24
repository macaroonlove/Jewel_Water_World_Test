using Cysharp.Threading.Tasks;
using JWW_Map;
using System.Collections.Generic;
using UnityEngine;

namespace JWW_Puzzle
{
    public class BlockSystem : MonoBehaviour, IPuzzleSystem
    {
        [SerializeField] private GameObject _blockPrefab;

        private PoolSystem _poolSystem;
        private Vector3 _boardOffset;

        private BoardModel _board;
        private PuzzleFSM _fsm;

        private readonly List<BlockController> _spawnedBlocks = new List<BlockController>();

        public void Initialize(MapData data)
        {
            _poolSystem = PuzzleManager.Instance.GetSubSystem<PoolSystem>();
            _boardOffset = new Vector3((data.mapLayout.boardWidth - 1) * 0.5f, (data.mapLayout.boardHeight - 1) * 0.5f, 0);

            _board = new BoardModel(data.mapLayout.boardWidth, data.mapLayout.boardHeight);

            var detector = new BoardMatchDetectorLogic(_board);
            var gravity = new BoardGravityLogic(_board, data.mapLayout, (spawnPos) => { return SpawnBlock(spawnPos, data); });
            var animator = new BoardAnimatorLogic(_boardOffset);

            _fsm = new PuzzleFSM(_board, data.mapLayout, detector, gravity, animator, (spawnPos) => { return SpawnBlock(spawnPos, data); });

            ClearBoard();
            CreateBoard(data);
            ApplyBoardScale(data);
        }

        public void Deinitialize()
        {
            ClearBoard();
            _board = null;
        }

        #region 보드 생성
        public void CreateBoard(MapData data)
        {
            if (data.mapLayout == null) return;

            foreach (var tile in data.mapLayout.tiles)
            {
                if (tile.itemData == null) continue;

                var obj = _poolSystem.Spawn(_blockPrefab, transform);
                obj.transform.localPosition = new Vector3(tile.position.x, tile.position.y, 0) - _boardOffset;

                var block = obj.GetComponent<BlockController>();
                block.Initialize();
                block.SetBlock(tile.position, tile.itemData, tile.subIndex);

                _board.Set(tile.position, block);
                _spawnedBlocks.Add(block);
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
            foreach (var block in _spawnedBlocks)
            {
                block.Clear();
                _poolSystem.DeSpawn(block.gameObject);
            }

            _spawnedBlocks.Clear();
            transform.localScale = Vector3.one;
        }
        #endregion

        public void TrySwap(BlockController block, Vector2Int dir)
        {
            var target = _board.Get(block.pos.x + dir.x, block.pos.y + dir.y);
            if (target == null) return;

            _fsm.TrySwap(block, target).Forget();
        }

        private BlockController SpawnBlock(Vector2Int pos, MapData data)
        {
            var obj = _poolSystem.Spawn(_blockPrefab, transform);
            obj.transform.localPosition = new Vector3(pos.x, pos.y, 0) - _boardOffset;

            var block = obj.GetComponent<BlockController>();
            block.Initialize();

            var jewelItem = data.mapLayout.palette.Find(item => item is JewelItemData) as JewelItemData;

            if (jewelItem != null)
            {
                int randomColorIndex = Random.Range(0, jewelItem.GetColorCount());

                block.SetBlock(pos, jewelItem, randomColorIndex);
            }

            _spawnedBlocks.Add(block);
            return block;
        }
    }
}