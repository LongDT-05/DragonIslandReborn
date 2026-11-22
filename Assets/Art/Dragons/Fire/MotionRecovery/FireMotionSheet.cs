using System;
using System.Collections.Generic;
using UnityEngine;

namespace DragonIslandReborn.Art.FireDragon
{
    // Each Unity sprite is sliced once and reused by every presenter. Source timing is in seconds.
    internal static class FireMotionSheet
    {
        const string Root = "FireMotionRecovery/";
        const int Padding = 2;
        static Catalog catalog;
        static readonly Dictionary<string, Clip> clipsByName = new Dictionary<string, Clip>(StringComparer.Ordinal);
        static readonly Dictionary<string, Sprite[]> cache = new Dictionary<string, Sprite[]>(StringComparer.Ordinal);

        // Assigned by Unity JsonUtility.
#pragma warning disable CS0649
        [Serializable]
        sealed class Catalog
        {
            public Clip[] clips;
            public float release;
        }

        [Serializable]
        internal sealed class Clip
        {
            public string name;
            public int width, height, columns, count, anchorX, anchorY, ppu;
            public int[] order;
            public float[] ends;
            public bool loop;
            internal bool Locomotion => name.EndsWith("_walk", StringComparison.Ordinal)
                || name.EndsWith("_fly", StringComparison.Ordinal);
            internal float Duration => ends[ends.Length - 1];

            internal int Frame(float time) => order[Segment(ClipTime(time))];

            internal PoseBlend Blend(float time, float holdCurrentUntil = 0f)
            {
                float at = ClipTime(time);
                int segment = Segment(at);
                int from = order[segment];
                if (!loop && segment == order.Length - 1) return new PoseBlend(segment, from, from, 0f);
                int next = order[(segment + 1) % order.Length];
                float end = ends[segment];
                // The source changes wing overlap sharply on these two downstroke/upstroke cuts.
                bool wingTurn = name == "adult_fly" && (from == 1 || from == 4);
                float window = wingTurn ? .035f : Locomotion ? .22f : .16f;
                float start = Mathf.Max(segment == 0 ? 0f : ends[segment - 1], end - window);
                start = Mathf.Max(start, holdCurrentUntil);
                float t = at <= start || start >= end || from == next ? 0f : Mathf.Clamp01((at - start) / (end - start));
                return new PoseBlend(segment, from, next, Locomotion ? t : t * t * (3f - 2f * t));
            }

            float ClipTime(float time) => loop ? Mathf.Max(time, 0f) % Duration : Mathf.Clamp(time, 0f, Duration);

            int Segment(float at)
            {
                for (int i = 0; i < ends.Length; i++)
                    if (at < ends[i]) return i;
                return order.Length - 1;
            }
        }

#pragma warning restore CS0649

        internal readonly struct PoseBlend
        {
            internal readonly int Segment, From, Next;
            internal readonly float Weight;

            internal PoseBlend(int segment, int from, int next, float weight)
            {
                Segment = segment;
                From = from;
                Next = next;
                Weight = weight;
            }
        }

        static Catalog Source
        {
            get
            {
                if (catalog != null) return catalog;
                var text = Resources.Load<TextAsset>(Root + "catalog");
                if (text != null)
                {
                    catalog = JsonUtility.FromJson<Catalog>(text.text);
                    if (catalog?.clips != null)
                        foreach (var clip in catalog.clips) clipsByName.Add(clip.name, clip);
                }
                return catalog;
            }
        }

        internal static float Release => Source?.release ?? .60f;

        internal static Clip Find(string name)
        {
            return Source == null || !clipsByName.TryGetValue(name, out Clip clip) ? null : clip;
        }

        internal static Sprite Sample(string name, float time)
        {
            Clip clip = Find(name);
            return clip == null ? null : GetFrame(clip, clip.Frame(time));
        }

        internal static Sprite GetFrame(Clip clip, int index)
        {
            string name = clip.name;
            if (!cache.TryGetValue(name, out Sprite[] sprites))
            {
                var texture = Resources.Load<Texture2D>(Root + name);
                if (texture == null) return null;
                sprites = new Sprite[clip.count];
                int cellWidth = clip.width + Padding * 2;
                int cellHeight = clip.height + Padding * 2;
                if (texture.width < cellWidth * clip.columns
                    || texture.height < cellHeight * ((clip.count + clip.columns - 1) / clip.columns))
                    return null;
                var pivot = new Vector2((float)clip.anchorX / clip.width, 1f - (float)clip.anchorY / clip.height);
                for (int i = 0; i < sprites.Length; i++)
                {
                    int x = i % clip.columns * cellWidth + Padding;
                    int y = texture.height - (i / clip.columns * cellHeight + Padding + clip.height);
                    sprites[i] = Sprite.Create(texture, new Rect(x, y, clip.width, clip.height), pivot, clip.ppu,
                        0, SpriteMeshType.FullRect, Vector4.zero, false);
                    sprites[i].name = name + "_" + (i + 1);
                }
                cache.Add(name, sprites);
            }
            return sprites[index];
        }
    }
}
