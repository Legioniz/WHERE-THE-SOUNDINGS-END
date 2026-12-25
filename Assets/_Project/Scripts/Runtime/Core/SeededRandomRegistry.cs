using System;
using System.Collections.Generic;
using System.Globalization;
using WhereTheSoundingsEnd.Persistence;

namespace WhereTheSoundingsEnd.Core
{
    /// <summary>
    /// Engine-independent registry of isolated, save-persistent PCG32 streams derived from a world seed.
    /// Each gameplay subsystem owns a distinct stream ID so one system never perturbs another.
    /// </summary>
    public sealed class SeededRandomRegistry
    {
        public const string SeaStateStreamId = "world.sea_state";
        public const string FishingStreamId = "world.fishing";
        public const string HarvestingStreamId = "world.harvesting";
        public const string AtmosphereStreamId = "world.atmosphere";

        private readonly Dictionary<string, Pcg32Random> _streams =
            new Dictionary<string, Pcg32Random>(StringComparer.Ordinal);
        private string _worldSeed;

        public string WorldSeed => _worldSeed;

        public SeededRandomRegistry(string worldSeed = null)
        {
            _worldSeed = string.IsNullOrWhiteSpace(worldSeed)
                ? Guid.NewGuid().ToString("N")
                : worldSeed.Trim();
        }

        public Pcg32Random GetStream(string streamId)
        {
            if (string.IsNullOrWhiteSpace(streamId))
                throw new ArgumentException("A non-empty random stream ID is required.", nameof(streamId));

            string key = streamId.Trim();
            Pcg32Random existing;
            if (_streams.TryGetValue(key, out existing))
                return existing;

            ulong seed = Hash64(_worldSeed + "|" + key);
            ulong streamSelector = Hash64("stream|" + key);
            Pcg32Random created = new Pcg32Random(seed, streamSelector);
            _streams[key] = created;
            return created;
        }

        public void ResetSeed(string worldSeed)
        {
            _worldSeed = string.IsNullOrWhiteSpace(worldSeed)
                ? Guid.NewGuid().ToString("N")
                : worldSeed.Trim();
            _streams.Clear();
        }

        public void CaptureSaveData(SaveGameData data)
        {
            if (data == null || data.progress == null)
                throw new ArgumentNullException(nameof(data), "Save data must contain progress state.");

            data.worldSeed = _worldSeed;
            if (data.progress.randomStreams == null)
                data.progress.randomStreams = new List<RandomStreamSaveData>();

            data.progress.randomStreams.Clear();
            List<string> keys = new List<string>(_streams.Keys);
            keys.Sort(StringComparer.Ordinal);
            for (int i = 0; i < keys.Count; i++)
            {
                string key = keys[i];
                Pcg32Random rng = _streams[key];
                data.progress.randomStreams.Add(new RandomStreamSaveData
                {
                    streamId = key,
                    state = rng.State.ToString(CultureInfo.InvariantCulture),
                    increment = rng.Increment.ToString(CultureInfo.InvariantCulture)
                });
            }
        }

        public bool TryValidateSaveData(SaveGameData data, out string error)
        {
            error = null;
            if (data == null || data.progress == null || data.progress.randomStreams == null)
            {
                error = "The save contains invalid random stream state.";
                return false;
            }

            HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < data.progress.randomStreams.Count; i++)
            {
                RandomStreamSaveData entry = data.progress.randomStreams[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.streamId) || !seen.Add(entry.streamId))
                {
                    error = "The save contains a malformed or duplicate random stream ID.";
                    return false;
                }

                ulong state;
                ulong increment;
                if (!ulong.TryParse(entry.state, NumberStyles.None, CultureInfo.InvariantCulture, out state) ||
                    !ulong.TryParse(entry.increment, NumberStyles.None, CultureInfo.InvariantCulture, out increment))
                {
                    error = "The save contains an unparseable PCG32 state for stream '" + entry.streamId + "'.";
                    return false;
                }
            }

            return true;
        }

        public void RestoreSaveData(SaveGameData data)
        {
            if (data == null || data.progress == null) return;

            string error;
            if (!TryValidateSaveData(data, out error))
                throw new InvalidOperationException(error);

            if (!string.IsNullOrWhiteSpace(data.worldSeed))
                _worldSeed = data.worldSeed.Trim();

            _streams.Clear();
            if (data.progress.randomStreams == null) return;

            for (int i = 0; i < data.progress.randomStreams.Count; i++)
            {
                RandomStreamSaveData entry = data.progress.randomStreams[i];
                ulong state = ulong.Parse(entry.state, NumberStyles.None, CultureInfo.InvariantCulture);
                ulong increment = ulong.Parse(entry.increment, NumberStyles.None, CultureInfo.InvariantCulture);
                _streams[entry.streamId] = Pcg32Random.FromState(state, increment);
            }
        }

        /// <summary>
        /// Creates a stateless, order-independent PCG32 generator keyed to a world seed and event ID.
        /// Use for world-position loot/survey rolls that must not depend on prior RNG call order.
        /// </summary>
        public static Pcg32Random CreateKeyed(string worldSeed, string eventKey)
        {
            ulong seed = Hash64((worldSeed ?? string.Empty) + "|keyed|" + (eventKey ?? string.Empty));
            ulong stream = Hash64("keyed-stream|" + (eventKey ?? string.Empty));
            return new Pcg32Random(seed, stream);
        }

        /// <summary>Stable 64-bit FNV-1a hash used to derive deterministic per-stream seeds.</summary>
        public static ulong Hash64(string text)
        {
            const ulong offsetBasis = 14695981039346656037UL;
            const ulong prime = 1099511628211UL;
            ulong hash = offsetBasis;
            if (text == null) return hash;

            for (int i = 0; i < text.Length; i++)
            {
                hash ^= text[i];
                hash *= prime;
            }
            return hash;
        }
    }
}
