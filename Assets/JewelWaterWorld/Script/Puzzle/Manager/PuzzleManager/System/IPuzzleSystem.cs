using JWW_Map;

namespace JWW_Puzzle
{
    public interface IPuzzleSystem
    {
        void Initialize(MapData data);
        void Deinitialize();
    }
}