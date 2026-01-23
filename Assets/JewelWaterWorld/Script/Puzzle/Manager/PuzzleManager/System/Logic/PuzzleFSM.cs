using Cysharp.Threading.Tasks;
using JWW_Map;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace JWW_Puzzle
{
    public enum PuzzleState
    {
        Waiting,
        Swapping,
        Matching,
        Removing,
        Gravity,
    }

    public struct MatchInfo
    {
        public List<BlockController> matchedBlocks;
        public MatchType type;

        public enum MatchType { None, Match3, Match4, Match5, Square2x2 }
    }

    public class PuzzleFSM
    {
        public PuzzleState current { get; private set; } = PuzzleState.Waiting;

        private readonly BoardModel _board;
        private readonly MapLayoutTemplate _layout;
        private readonly BoardMatchDetectorLogic _detector;
        private readonly BoardGravityLogic _gravity;
        private readonly BoardAnimatorLogic _animator;

        public PuzzleFSM(BoardModel board, MapLayoutTemplate layout, BoardMatchDetectorLogic detector, BoardGravityLogic gravity, BoardAnimatorLogic animator)
        {
            _board = board;
            _layout = layout;
            _detector = detector;
            _gravity = gravity;
            _animator = animator;
        }

        public async UniTask TrySwap(BlockController a, BlockController b)
        {
            // 입력 대기
            if (current != PuzzleState.Waiting) return;

            // 첫 교체
            current = PuzzleState.Swapping;
            _board.Swap(a.pos, b.pos);
            await _animator.PlaySwap(a, b);

            // 첫 매칭 체크
            current = PuzzleState.Matching;
            var ma = _detector.Check(a);
            var mb = _detector.Check(b);

            if (ma.type == MatchInfo.MatchType.None && mb.type == MatchInfo.MatchType.None)
            {
                _board.Swap(a.pos, b.pos);
                await _animator.PlaySwap(a, b);
                current = PuzzleState.Waiting;
                return;
            }

            while (true)
            {
                // 보드의 모든 매칭 찾아서 지우기
                current = PuzzleState.Removing;
                var allMatches = GetAllBoardMatches();

                // 매치가 없으면 종료
                if (allMatches.Count == 0) break;

                var removeTasks = new List<UniTask>();
                foreach (var target in allMatches)
                {
                    _board.Clear(target.pos);
                    removeTasks.Add(_animator.PlayRemove(target));
                }
                await UniTask.WhenAll(removeTasks);

                // 낙하 및 리필
                current = PuzzleState.Gravity;
                // 기존 블록들 먼저 낙하
                var drops = _gravity.CalculateDrops();
                var dropTasks = drops.Select(d => _animator.PlayDrop(d.block, d.to, 0)).ToList();

                var refillColumnTasks = new List<UniTask>();
                for (int x = 0; x < _board.width; x++)
                {
                    refillColumnTasks.Add(ProcessColumnRefill(x));
                }

                // 기존 낙하들과 각 열의 리필 작업이 모두 끝날 때까지 대기
                await UniTask.WhenAll(UniTask.WhenAll(dropTasks), UniTask.WhenAll(refillColumnTasks));
            }

            current = PuzzleState.Waiting;
        }

        private HashSet<BlockController> GetAllBoardMatches()
        {
            var allMatchBlocks = new HashSet<BlockController>();
            for (int x = 0; x < _board.width; x++)
            {
                for (int y = 0; y < _board.height; y++)
                {
                    var b = _board.Get(x, y);
                    if (b == null) continue;

                    var res = _detector.Check(b);
                    if (res.type != MatchInfo.MatchType.None)
                    {
                        foreach (var m in res.matchedBlocks) allMatchBlocks.Add(m);
                    }
                }
            }
            return allMatchBlocks;
        }

        private async UniTask ProcessColumnRefill(int x)
        {
            int entryY = _gravity.GetEntryY(x);
            if (entryY == -1) return;

            // 아래에서 위로 빈칸을 찾으며 하나씩 채움
            for (int y = 0; y <= entryY; y++)
            {
                Vector2Int targetPos = new Vector2Int(x, y);

                if (_layout.IsContains(targetPos) && _board.Get(x, y) == null)
                {
                    // 입구(entryY + 1)에서 블록 생성
                    var newBlock = _gravity.SpawnAtEntry(x, entryY, targetPos);

                    if (newBlock != null)
                    {
                        // 하나가 입구에서 출발하는 애니메이션을 시작하고,
                        // 아주 짧은 딜레이를 주어 다음 블록과 간격을 벌림
                        await UniTask.WhenAll(_animator.PlayDrop(newBlock, targetPos, 0), UniTask.Delay(TimeSpan.FromSeconds(0.12f)));
                    }
                }
            }
        }
    }
}