using System;
using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>One 16-pixel conduit tile. mask: N = 1, E = 2, S = 4, W = 8 (which neighbours it connects to).</summary>
    [Serializable]
    public class PipeCell
    {
        public SpriteRenderer renderer;
        public int mask;
        [Tooltip("Every pipe that passes through this tile (junction tiles belong to several).")]
        public FlowChannel[] owners;
    }

    /// <summary>
    /// Draws the water network as conduit tiles set into the wall and keeps them in step with the real flow:
    /// dry pipes are inactive (stone only), flowing pipes animate in aqua, and the pipe feeding an over-pressured gate
    /// shows the unstable (broken contour) tiles. Tiles are swapped, never tinted.
    /// </summary>
    public class PipeNetworkView : MonoBehaviour
    {
        public PipeCell[] cells;
        public Sprite[] inactiveByMask = new Sprite[16];
        public Sprite[] unstableByMask = new Sprite[16];
        [Tooltip("Animated flow frames, laid out frame * 16 + mask.")]
        public Sprite[] activeFrames = new Sprite[0];
        public int activeFrameCount = 4;
        public float activeFps = 6f;

        void Update()
        {
            if (cells == null) return;
            int frame = activeFrameCount > 0 ? (int)(Time.time * activeFps) % activeFrameCount : 0;

            foreach (var cell in cells)
            {
                if (cell.renderer == null) continue;
                bool flowing = false, unstable = false;
                if (cell.owners != null)
                {
                    foreach (var o in cell.owners)
                    {
                        if (o == null) continue;
                        flowing |= o.IsFlowing;
                        unstable |= o.IsFlowing && o.IsUnstable;
                    }
                }

                Sprite s = Pick(cell.mask, flowing, unstable, frame);
                if (s != null && cell.renderer.sprite != s) cell.renderer.sprite = s;
            }
        }

        Sprite Pick(int mask, bool flowing, bool unstable, int frame)
        {
            mask = Mathf.Clamp(mask, 0, 15);
            if (unstable && unstableByMask != null && unstableByMask.Length > mask && unstableByMask[mask] != null) return unstableByMask[mask];
            if (flowing && activeFrames != null)
            {
                int index = frame * 16 + mask;
                if (index >= 0 && index < activeFrames.Length && activeFrames[index] != null) return activeFrames[index];
            }
            return inactiveByMask != null && inactiveByMask.Length > mask ? inactiveByMask[mask] : null;
        }
    }
}
