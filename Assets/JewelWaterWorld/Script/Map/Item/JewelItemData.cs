using System;
using System.Collections.Generic;
using UnityEngine;

namespace JWW_Map
{
    public enum JewelColor
    {
        Red,
        Blue,
        Green,
        Yellow,
        Purple,
        Pink
    };

    [Serializable]
    public struct JewelInfo
    {
        public JewelColor color;
        public Sprite icon;
        public GameObject prefab;
    }

    [CreateAssetMenu(menuName = "JWW/Items/Jewel")]
    public class JewelItemData : BoardItemData
    {
        [SerializeField] private List<JewelInfo> jewelList = new List<JewelInfo>();

        public override string GetCategory() => "Jewel";

        // 색상(Index)에 맞는 프리팹과 아이콘 반환
        public override GameObject GetPrefab(int index = 0) => jewelList[index].prefab;
        public override Sprite GetIcon(int index = 0) => jewelList[index].icon;

        // 색상 개수 확인용
        public int GetColorCount() => jewelList.Count;

        private void Reset()
        {
            InitializeJewelList();
        }

        [ContextMenu("리스트 초기화")]
        private void InitializeJewelList()
        {
            if (jewelList.Count > 0) return;

            string[] names = Enum.GetNames(typeof(JewelColor));
            for (int i = 0; i < names.Length; i++)
            {
                jewelList.Add(new JewelInfo()
                {
                    color = (JewelColor)i,
                    icon = null,
                    prefab = null
                });
            }
        }
    }
}