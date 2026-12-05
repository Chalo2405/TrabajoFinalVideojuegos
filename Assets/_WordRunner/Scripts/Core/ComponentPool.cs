// ============================================================================
// RF8 - Object pooling genérico.
//
// En vez de Instantiate/Destroy en cada uso (que genera basura para el GC y
// tirones de FPS), los objetos se crean una vez y se REUTILIZAN:
//
//   Get()     -> saca un objeto libre (o crea uno si no queda ninguno)
//   Release() -> lo devuelve a la reserva para usarlo otra vez
//
// Truco: la raíz de la reserva está DESACTIVADA. Al colgar un objeto de ella
// queda inactivo automáticamente, y los objetos nuevos no ejecutan Awake ni
// "Play On Awake" hasta que alguien los pide con Get().
//
// Se usa para las palabras (LevelLoader) y las partículas (ParticlePool), y sirve
// para cualquier Component (obstáculos, proyectiles...).
// ============================================================================
using System.Collections.Generic;
using UnityEngine;

namespace WordRunner.Core
{
    /// <summary>Opcional: avisos al sacar/devolver un objeto para reiniciar su estado.</summary>
    public interface IPoolable
    {
        void OnTakenFromPool();
        void OnReturnedToPool();
    }

    public class ComponentPool<T> where T : Component
    {
        private readonly T _prefab;
        private readonly Transform _root;
        private readonly Stack<T> _free = new();
        private readonly HashSet<T> _inPool = new();

        /// <summary>Objetos creados en total (activos + en reserva).</summary>
        public int CountAll { get; private set; }
        /// <summary>Objetos esperando en la reserva.</summary>
        public int CountInactive => _free.Count;
        /// <summary>Objetos en uso ahora mismo.</summary>
        public int CountActive => CountAll - _free.Count;

        /// <param name="prefab">Plantilla a clonar.</param>
        /// <param name="prewarm">Cuántos crear por adelantado (evita instanciar en mitad del juego).</param>
        /// <param name="persistent">True para que la reserva sobreviva a los cambios de escena.</param>
        public ComponentPool(T prefab, int prewarm = 0, bool persistent = false)
        {
            _prefab = prefab;
            var rootGo = new GameObject($"[Pool] {prefab.name}");
            rootGo.SetActive(false); // todo lo que cuelga de aquí queda inactivo
            if (persistent && Application.isPlaying) Object.DontDestroyOnLoad(rootGo);
            _root = rootGo.transform;
            for (int i = 0; i < prewarm; i++) Push(Create());
        }

        /// <summary>Saca un objeto (reutilizado si hay uno libre) y lo coloca en el mundo.</summary>
        public T Get(Vector3 position, Transform parent = null)
        {
            T item = null;
            while (_free.Count > 0 && item == null) item = _free.Pop(); // por si alguno se destruyó por fuera
            if (item == null) item = Create();
            else _inPool.Remove(item);

            item.transform.SetParent(parent, false);
            item.transform.position = position;
            item.gameObject.SetActive(true);
            if (item is IPoolable poolable) poolable.OnTakenFromPool();
            return item;
        }

        /// <summary>Devuelve un objeto a la reserva. Devolverlo dos veces no tiene efecto.</summary>
        public void Release(T item)
        {
            if (item == null || _inPool.Contains(item)) return;
            if (item is IPoolable poolable) poolable.OnReturnedToPool();
            Push(item);
        }

        private void Push(T item)
        {
            item.transform.SetParent(_root, false);
            _free.Push(item);
            _inPool.Add(item);
        }

        private T Create()
        {
            var item = Object.Instantiate(_prefab, _root); // nace inactivo (raíz desactivada)
            item.name = _prefab.name;
            CountAll++;
            return item;
        }
    }
}
