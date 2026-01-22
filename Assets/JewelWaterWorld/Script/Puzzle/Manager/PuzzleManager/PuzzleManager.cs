using FrameWork;
using JWW_Map;
using System;
using System.Collections.Generic;

namespace JWW_Puzzle
{
    public class PuzzleManager : Singleton<PuzzleManager>
    {
        public MapData _mapData;

        private Dictionary<Type, IPuzzleSystem> _subSystems = new Dictionary<Type, IPuzzleSystem>();

        protected override void Awake()
        {
            base.Awake();

            var systems = this.GetComponentsInChildren<IPuzzleSystem>(true);
            foreach (var system in systems)
            {
                var type = system.GetType();
                _subSystems.Add(type, system);

                var baseType = type.BaseType;
                while (baseType != null && typeof(IPuzzleSystem).IsAssignableFrom(baseType))
                {
                    if (!_subSystems.ContainsKey(baseType))
                    {
                        _subSystems.Add(baseType, system);
                    }
                    baseType = baseType.BaseType;
                }
            }
        }

        private void Start()
        {
            InitializePuzzle(_mapData);
        }

        public void InitializePuzzle(MapData data)
        {
            foreach (var system in new HashSet<IPuzzleSystem>(_subSystems.Values))
            {
                system.Initialize(data);
            }
        }

        public void DeinitializePuzzle()
        {
            foreach (var item in _subSystems.Values)
            {
                item.Deinitialize();
            }
        }

        public T GetSubSystem<T>() where T : IPuzzleSystem
        {
            _subSystems.TryGetValue(typeof(T), out var subSystem);
            return (T)subSystem;
        }
    }
}