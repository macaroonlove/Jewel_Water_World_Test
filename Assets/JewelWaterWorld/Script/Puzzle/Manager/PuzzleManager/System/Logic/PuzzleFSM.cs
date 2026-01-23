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

                while (true)
                {
                    // 기존 블록들 흐름 이동
                    var drops = _gravity.CalculateDrops();
                    
                    // 신규 블록 생성
                    var newBlocks = _gravity.RefillFlowStarts();

                    if (drops.Count == 0 && newBlocks.Count == 0) break;

                    // 애니메이션 처리
                    var tasks = new List<UniTask>();
                    foreach (var d in drops)
                    {
                        tasks.Add(_animator.PlayDrop(d.block, d.to, 0));
                    }

                    foreach (var newBlock in newBlocks)
                    {
                        tasks.Add(_animator.PlayDrop(newBlock, newBlock.pos, 0));
                    }   

                    await UniTask.WhenAll(tasks);

                    // 한 칸씩 이동하는 느낌을 위해 딜레이
                    await UniTask.Delay(TimeSpan.FromSeconds(0.05f));
                }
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
    }
}