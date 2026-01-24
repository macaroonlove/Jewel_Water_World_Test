using Cysharp.Threading.Tasks;
using JWW_Map;
using System;
using System.Collections.Generic;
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
        public Vector2Int originPos;

        public enum MatchType
        {
            None,
            Match3,
            LineHorizontal, // 4개 가로
            LineVertical,   // 4개 세로
            Bomb,           // L자 (폭탄)
            XShape,         // T자 (X자 보석)
            Rainbow,        // 5개 (무지개)
            Square2x2       // 2x2 (가오리)
        }
    }

    public class PuzzleFSM
    {
        public PuzzleState current { get; private set; } = PuzzleState.Waiting;

        private readonly BoardModel _board;
        private readonly MapLayoutTemplate _layout;
        private readonly BoardMatchDetectorLogic _detector;
        private readonly BoardGravityLogic _gravity;
        private readonly BoardAnimatorLogic _animator;
        private readonly Func<Vector2Int, BlockController> _spawnFunc;

        public PuzzleFSM(BoardModel board, MapLayoutTemplate layout, BoardMatchDetectorLogic detector, BoardGravityLogic gravity, BoardAnimatorLogic animator, Func<Vector2Int, BlockController> spawnFunc)
        {
            _board = board;
            _layout = layout;
            _detector = detector;
            _gravity = gravity;
            _animator = animator;
            _spawnFunc = spawnFunc;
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

            List<MatchInfo> priorityMatches = new List<MatchInfo>();
            if (ma.type != MatchInfo.MatchType.None) priorityMatches.Add(ma);
            if (mb.type != MatchInfo.MatchType.None) priorityMatches.Add(mb);

            while (true)
            {
                // 보드의 모든 매칭 찾아서 지우기
                current = PuzzleState.Removing;
                var allMatches = GetAllMatchInfos(priorityMatches);
                if (allMatches.Count == 0) break;

                var removeTasks = new List<UniTask>();
                var specialSpawns = new List<(Vector2Int pos, MatchInfo.MatchType type, int color)>();

                foreach (var match in allMatches)
                {
                    if (match.type != MatchInfo.MatchType.Match3)
                    {
                        int color = match.matchedBlocks[0].colorIndex;
                        specialSpawns.Add((match.originPos, match.type, color));
                    }

                    foreach (var target in match.matchedBlocks)
                    {
                        if (_board.Get(target.pos) == null) continue;
                        _board.Clear(target.pos);
                        removeTasks.Add(_animator.PlayRemove(target));
                    }
                }

                priorityMatches.Clear();

                await UniTask.WhenAll(removeTasks);

                // 특수 블록 소환
                foreach (var sp in specialSpawns)
                {
                    // 이미 다른 매칭으로 인해 블록이 들어찼는지 확인 (중복 방지)
                    if (_board.Get(sp.pos) != null) continue;

                    // 데이터 로드 및 생성 (DataManager에서 SO를 가져온다고 가정)
                    var specialData = GetSpecialData(sp.type);
                    var newBlock = _spawnFunc.Invoke(sp.pos); // 풀에서 생성
                    newBlock.SetBlock(sp.pos, specialData, sp.color);

                    _board.Set(sp.pos, newBlock);
                    // 소환 애니메이션 (TCS 기반)
                    await _animator.PlaySpecialSpawn(newBlock);
                }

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

        private List<MatchInfo> GetAllMatchInfos(List<MatchInfo> priorityMatches)
        {
            var infos = new List<MatchInfo>(priorityMatches);
            var processed = new HashSet<BlockController>();

            // 이미 우선순위로 잡힌 블록들은 미리 처리
            foreach (var pm in priorityMatches)
            {
                foreach (var b in pm.matchedBlocks) processed.Add(b);
            }

            for (int x = 0; x < _board.width; x++)
            {
                for (int y = 0; y < _board.height; y++)
                {
                    var b = _board.Get(x, y);
                    if (b == null || processed.Contains(b)) continue;

                    var res = _detector.Check(b);
                    if (res.type != MatchInfo.MatchType.None)
                    {
                        infos.Add(res);
                        foreach (var m in res.matchedBlocks) processed.Add(m);
                    }
                }
            }
            return infos;
        }

        private BoardItemData GetSpecialData(MatchInfo.MatchType type)
        {
            return type switch
            {
                MatchInfo.MatchType.LineHorizontal => _layout.palette[1],
                MatchInfo.MatchType.LineVertical => _layout.palette[2],
                MatchInfo.MatchType.XShape => _layout.palette[3],
                MatchInfo.MatchType.Bomb => _layout.palette[4],
                MatchInfo.MatchType.Square2x2 => _layout.palette[4],
                MatchInfo.MatchType.Rainbow => _layout.palette[6],
                _ => _layout.palette[0]
            };
        }
    }
}