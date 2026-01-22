using System;

namespace JWW_Map
{
    [Serializable]
    public class MapData
    {
        public string stageName;

        [MapLayout] public MapLayoutTemplate mapLayout;
    }
}