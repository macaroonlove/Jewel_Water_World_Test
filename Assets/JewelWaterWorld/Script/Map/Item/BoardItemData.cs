using UnityEngine;

namespace JWW_Map
{
    public abstract class BoardItemData : ScriptableObject
    {
        /// <summary>
        /// 카테고리 구분
        /// </summary>
        public abstract string GetCategory();

        /// <summary>
        /// 에디터 팔레트에서 보여줄 메인 아이콘
        /// </summary>
        public abstract Sprite GetIcon(int index = 0);

        /// <summary>
        /// 실제로 배치될 프리팹
        /// </summary>
        public abstract GameObject GetPrefab(int index = 0);
    }
}