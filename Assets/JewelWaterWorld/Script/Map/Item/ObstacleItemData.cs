using UnityEngine;

namespace JWW_Map
{
    [CreateAssetMenu(menuName = "JWW/Items/Obstacle")]
    public class ObstacleItemData : BoardItemData
    {
        [SerializeField] private Sprite icon;
        [SerializeField] private GameObject prefab;

        [field: SerializeField] public int hp { get; protected set; } = 1;
        [field: SerializeField] public bool blockFalling { get; protected set; }

        public override string GetCategory() => "Obstacle";
        public override Sprite GetIcon(int index = 0) => icon;
        public override GameObject GetPrefab(int index = 0) => prefab;
    }
}