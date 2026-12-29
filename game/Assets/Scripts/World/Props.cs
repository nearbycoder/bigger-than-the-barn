using System;
using System.Collections.Generic;
using UnityEngine;
using Bttb.Rules;

namespace Bttb
{
    /// <summary>
    /// Everything that stands in the valley, drawn by the thousand with instancing: scenery and loot alike, with levels of detail, culling by cell and by size on screen, and a mirror pass. OWNER: props agent.
    /// A prop is an int. Things that move (carried, flying, sinking) are taken out of here and become ordinary objects (Models.Spawn) until they are put back.
    /// </summary>
    public sealed class Props : MonoBehaviour
    {
        public int Count => 0;
        public ItemKind KindOf(int i) => null;             // null for scenery
        public string ModelOf(int i) => null; public Vector3 PosOf(int i) => default; public Quaternion RotOf(int i) => Quaternion.identity; public float ScaleOf(int i) => 1;
        /// <summary>Middle of the thing, and half its longest side, in the world.</summary>
        public Vector3 MidOf(int i) => default; public float RadiusOf(int i) => 1;
        public bool Here(int i) => false;
        /// <summary>Takes it out of the world. It grows back (pops up, brand new) after `again` seconds when nobody is close; 0 = never.</summary>
        public void Take(int i, float again) { }
        public void PutBack(int i, bool pop = true) { }
        /// <summary>Places something new at run time (gifts, tribute, things that were dropped). Returns its number.</summary>
        public int Add(string kind, Vector3 pos, float yaw = 0, float scale = 1, bool pop = true) => -1;
        public void Remove(int i) { }
        /// <summary>Fills `into` with stealable things that are here, within r of p. Cheap: uses the grid.</summary>
        public void Loot(Vector3 p, float r, List<int> into) { into.Clear(); }
        /// <summary>Any prop, scenery too (for collisions, burning, shaking).</summary>
        public void Near(Vector3 p, float r, List<int> into) { into.Clear(); }
        /// <summary>Makes one hop, shake or lean for a moment (roar, gust, bell). k = strength.</summary>
        public void Nudge(int i, Vector3 dir, float k) { }
        /// <summary>The marked target: drawn with a warm outline and a slow pulse. -1 none. reach: can it be lifted now.</summary>
        public void Mark(int i, bool reach) { } public void Glint(int i) { }
        /// <summary>Roof height or top of props at a point, for landing and for not flying through houses: highest solid top within r, or -1e9.</summary>
        public float TopAt(Vector3 p, float r) => -1e9f;
        public void Build() { }
    }
}
