using System;
using System.Collections.Generic;

namespace Re4QuadExtremeEditor.src.Class
{
    /// <summary>
    /// Temporary, session-only cache of loaded Room instances, keyed by (RoomKey,
    /// ModelSource). Unlike ItmModels/EtmModels.PreloadAll (a permanent, upfront,
    /// disk-backed preload of every item/enemy model), this only remembers rooms the
    /// user actually visited this run, and only for as long as they stay cached - it
    /// is never written to disk and never preloaded ahead of time.
    ///
    /// A Room's meshes/textures live in system RAM once loaded, but its VAO/VBO/EBO/
    /// texture handles are real GPU resources created by Room.UploadToGL() and
    /// destroyed by Room.ClearGL(). Caching a Room therefore means specifically NOT
    /// calling ClearGL() on it when the user navigates away - its GPU buffers stay
    /// alive and get reused as-is next time the same room is selected, skipping the
    /// full re-parse (SMD/Xcar files, textures) and re-upload entirely.
    ///
    /// Bounded to MaxCachedRooms: the least-recently-used entry beyond that count gets
    /// its GL resources released (via ClearGL) and is evicted, so switching through
    /// many different rooms in one session can't grow GPU memory usage without limit.
    /// </summary>
    public static class RoomCache
    {
        /// <summary>
        /// How many rooms (beyond the one currently active) stay cached with their GL
        /// buffers alive. Kept intentionally small since each cached room holds real
        /// GPU memory (VBO/EBO/textures) for as long as it's cached.
        /// </summary>
        public const int MaxCachedRooms = 3;

        private struct CacheKey : IEquatable<CacheKey>
        {
            public readonly string RoomKey;
            public readonly Enums.RoomModelLoadSource ModelSource;

            public CacheKey(string roomKey, Enums.RoomModelLoadSource modelSource)
            {
                RoomKey = roomKey;
                ModelSource = modelSource;
            }

            public bool Equals(CacheKey other) =>
                string.Equals(RoomKey, other.RoomKey, StringComparison.OrdinalIgnoreCase) &&
                ModelSource == other.ModelSource;

            public override bool Equals(object obj) => obj is CacheKey other && Equals(other);
            public override int GetHashCode() =>
                (RoomKey?.ToUpperInvariant().GetHashCode() ?? 0) * 397 ^ (int)ModelSource;
        }

        // Ordered by recency: front = most recently used, back = least recently used
        // (evicted first once MaxCachedRooms is exceeded).
        private static readonly LinkedList<CacheKey> _order = new LinkedList<CacheKey>();
        private static readonly Dictionary<CacheKey, Room> _cache = new Dictionary<CacheKey, Room>();

        /// <summary>
        /// Returns the cached Room for this room+source, or null if not cached. Marks
        /// the entry as most-recently-used on a hit.
        /// </summary>
        public static Room TryGet(string roomKey, Enums.RoomModelLoadSource modelSource)
        {
            var key = new CacheKey(roomKey, modelSource);
            if (_cache.TryGetValue(key, out Room room))
            {
                _order.Remove(key);
                _order.AddFirst(key);
                return room;
            }
            return null;
        }

        /// <summary>
        /// Stores a Room in the cache (its GL buffers must still be alive - do not call
        /// ClearGL() on it before this). If it's already cached under the same key, the
        /// existing entry is simply refreshed to most-recently-used. Evicts the
        /// least-recently-used room (releasing its GL resources) if this push would
        /// exceed MaxCachedRooms.
        /// </summary>
        public static void Put(string roomKey, Enums.RoomModelLoadSource modelSource, Room room)
        {
            if (room == null) return;
            var key = new CacheKey(roomKey, modelSource);

            if (_cache.ContainsKey(key))
            {
                _order.Remove(key);
                _order.AddFirst(key);
                return;
            }

            _cache[key] = room;
            _order.AddFirst(key);

            while (_order.Count > MaxCachedRooms)
            {
                var lruKey = _order.Last.Value;
                _order.RemoveLast();
                if (_cache.TryGetValue(lruKey, out Room lruRoom))
                {
                    try { lruRoom.ClearGL(); } catch { }
                    _cache.Remove(lruKey);
                }
            }
        }

        /// <summary>
        /// Removes a specific room from the cache if present, releasing its GL
        /// resources. Use when a room's underlying files change on disk (e.g. after
        /// re-saving/re-exporting it) so a stale cached copy isn't reused.
        /// </summary>
        public static void Invalidate(string roomKey, Enums.RoomModelLoadSource modelSource)
        {
            var key = new CacheKey(roomKey, modelSource);
            if (_cache.TryGetValue(key, out Room room))
            {
                try { room.ClearGL(); } catch { }
                _cache.Remove(key);
                _order.Remove(key);
            }
        }

        /// <summary>
        /// Clears every cached room, releasing all their GL resources. Call this when
        /// the GL context itself is being torn down (app close) or when the game
        /// directory changes, since cached rooms were loaded from the old directory.
        /// </summary>
        public static void ClearAll()
        {
            foreach (var kv in _cache)
            {
                try { kv.Value.ClearGL(); } catch { }
            }
            _cache.Clear();
            _order.Clear();
        }
    }
}
