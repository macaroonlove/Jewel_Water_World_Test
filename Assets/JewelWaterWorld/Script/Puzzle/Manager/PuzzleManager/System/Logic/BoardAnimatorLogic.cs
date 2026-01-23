using Cysharp.Threading.Tasks;
using DG.Tweening;
using UnityEngine;

namespace JWW_Puzzle
{
    public class BoardAnimatorLogic
    {
        private readonly Vector3 _offset;

        public BoardAnimatorLogic(Vector3 offset)
        {
            _offset = offset;
        }

        public UniTask PlaySwap(BlockController a, BlockController b)
        {
            float dur = 0.2f;
            var tcs = new UniTaskCompletionSource();

            Vector3 pa = a.transform.localPosition;
            Vector3 pb = b.transform.localPosition;

            a.transform.DOLocalMove(pb, dur);
            b.transform.DOLocalMove(pa, dur).OnComplete(() => tcs.TrySetResult());

            return tcs.Task;
        }

        public UniTask PlayRemove(BlockController block)
        {
            var tcs = new UniTaskCompletionSource();

            block.transform.DOScale(0f, 0.2f)
                .SetEase(Ease.InBack)
                .OnComplete(() => tcs.TrySetResult());

            return tcs.Task;
        }

        public UniTask PlayDrop(BlockController block, Vector2Int to, int order)
        {
            var tcs = new UniTaskCompletionSource();

            float currentY = block.transform.localPosition.y + _offset.y;
            float rawDistance = Mathf.Abs(currentY - to.y);

            float delay = order * 0.08f;
            float duration = 0.15f + (rawDistance * 0.03f);

            // 스케일 연출
            block.transform.DOScale(new Vector3(0.85f, 1.2f, 1f), 0.1f)
                .SetDelay(delay)
                .SetEase(Ease.OutQuad);

            // 이동 연출
            block.transform.DOLocalMove(new Vector3(to.x, to.y, 0) - _offset, duration)
                .SetDelay(delay)
                .SetEase(Ease.InCubic)
                .OnComplete(() =>
                {
                    block.transform.DOScale(Vector3.one, 0.2f).SetEase(Ease.OutBack);
                    block.transform.DOPunchPosition(new Vector3(0, -0.2f, 0), 0.3f, 8, 0.5f);
                    tcs.TrySetResult();
                });

            return tcs.Task;
        }
    }
}