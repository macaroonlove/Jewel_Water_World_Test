using JWW_Map;
using UnityEngine;

namespace JWW_Puzzle
{
    public class InputSystem : MonoBehaviour, IPuzzleSystem
    {
        [SerializeField] private LayerMask _blockLayer;
        [SerializeField] private float _swipeThreshold = 0.5f;

        private BlockController _selectedBlock;
        private Vector3 _startMousePos;
        private Camera _mainCam;
        private BlockSystem _blockSystem;
        private bool _isSwiped;

        public void Initialize(MapData data)
        {
            _mainCam = Camera.main;
            _blockSystem = PuzzleManager.Instance.GetSubSystem<BlockSystem>();
        }

        public void Deinitialize()
        {

        }

        private void Update()
        {
            if (Input.GetMouseButtonDown(0)) HandleDown();
            else if (Input.GetMouseButton(0)) HandleDrag();
            else if (Input.GetMouseButtonUp(0)) HandleUp();
        }

        private void HandleDown()
        {
            _isSwiped = false;
            _startMousePos = _mainCam.ScreenToWorldPoint(Input.mousePosition);

            RaycastHit2D hit = Physics2D.Raycast(_startMousePos, Vector2.zero, 0, _blockLayer);
            if (hit.collider != null)
            {
                _selectedBlock = hit.collider.GetComponent<BlockController>();
            }
        }

        private void HandleDrag()
        {
            if (_selectedBlock == null || _isSwiped) return;

            Vector3 currentMousePos = _mainCam.ScreenToWorldPoint(Input.mousePosition);
            Vector3 diff = currentMousePos - _startMousePos;

            // 드래그 거리가 임계값보다 커지면 방향 판정
            if (diff.magnitude > _swipeThreshold)
            {
                _isSwiped = true;
                Vector2Int dir = Vector2Int.zero;

                // X축 이동이 큰지, Y축 이동이 큰지 판정
                if (Mathf.Abs(diff.x) > Mathf.Abs(diff.y))
                {
                    dir.x = diff.x > 0 ? 1 : -1;
                }
                else
                {
                    dir.y = diff.y > 0 ? 1 : -1;
                }

                // BlockSystem에 이동 요청
                _blockSystem.TrySwap(_selectedBlock, dir);
            }
        }

        private void HandleUp()
        {
            _selectedBlock = null;
        }
    }
}
