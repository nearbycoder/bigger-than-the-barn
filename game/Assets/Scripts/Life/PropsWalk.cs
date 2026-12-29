using UnityEngine;

namespace Bttb
{
    public sealed partial class Props
    {
        /// <summary>Moves a prop that is alive, keeping its number, so that it can be marked and grabbed while it walks. Cheap enough for fifty a frame. OWNER: folk agent.</summary>
        public void Walk(int i, Vector3 p, Quaternion q)
        {
            if (!Here(i)) return; var K = kinds[kind[i]]; float s = scl[i]; int was = CellAt(ball[i].x, ball[i].z); var c = p + q * (K.C * s); pos[i] = p; rot[i] = q; float r = ball[i].w; bool large = (flag[i] & BIG) != 0;
            if (!large && CellAt(c.x, c.z) != was) { if (head[was] == i) head[was] = next[i]; else for (int j = head[was]; j >= 0; j = next[j]) if (next[j] == i) { next[j] = next[i]; break; } ball[i] = new Vector4(c.x, c.y, c.z, r); Link(i); }
            else { ball[i] = new Vector4(c.x, c.y, c.z, r); if (!large) { var e = new Vector3(r, r, r); cMin[was] = Vector3.Min(cMin[was], c - e); cMax[was] = Vector3.Max(cMax[was], c + e); int t = At(c.z) / Tile * Tiles + At(c.x) / Tile; tMin[t] = Vector3.Min(tMin[t], c - e); tMax[t] = Vector3.Max(tMax[t], c + e); } }
            if ((flag[i] & BUSY) == 0) Pose(i, 1, default, 0);
        }
    }
}
