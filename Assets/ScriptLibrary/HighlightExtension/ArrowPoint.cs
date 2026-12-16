/*****************************************************
* 版权声明：上海卓越睿新数码科技有限公司，保留所有版权
* 文件名称：HighlighterManager.cs
* 文件版本：1.0
* 创建时间：2020/11/24 01:11:01
* 作者名称：Xuxiaohao
* 文件描述：

*****************************************************/
using UnityEngine;
using DG.Tweening;

namespace WisdomTree.Xuxiaohao.Function
{
    public class ArrowPoint : MonoBehaviour
    {
        public Vector2 range = new Vector2(1, 1.08f);
        public float loopTime = 0.6f;
        Tweener Tweener;
        public void OnEnable()
        {
            if (Tweener != null)
            {
                Tweener.Kill();
            }
            Tweener = DOVirtual.Float(range.x, range.y, loopTime, (p) => transform.localScale = Vector3.one * p).SetEase(Ease.Linear).SetLoops(999, LoopType.Yoyo);
        }
        public void OnDisable()
        {
            if (Tweener != null)
            {
                // Tweener.Complete();
                Tweener.Kill();
            }
        }
        private void OnDestroy()
        {
            if (Tweener != null)
            {
                // Tweener.Complete();
                Tweener.Kill();
            }
        }
    }
}
