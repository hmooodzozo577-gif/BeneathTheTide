using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace BeneathTheTide.Tests
{
    /// <summary>
    /// A scripted player: plans a route over a grid built from the real colliders, then swims it through the real
    /// input path (GameInput.OverrideMove) and presses E through the real interactor. Closed gates block the route.
    /// </summary>
    public class PlaytestBot
    {
        const float Cell = 0.5f;
        static readonly Vector2 ProbeSize = new Vector2(1.35f, 1.05f);

        readonly PlayerController player;
        readonly PlayerInteractor interactor;
        readonly Rect bounds;
        readonly Collider2D[] hits = new Collider2D[8];
        ContactFilter2D filter;

        public PlaytestBot()
        {
            player = PlayerController.Instance;
            Assert.IsNotNull(player, "No PlayerController in the scene.");
            interactor = player.GetComponent<PlayerInteractor>();
            bounds = LevelController.Instance.cameraRig.bounds;
            filter = new ContactFilter2D { useTriggers = false };
        }

        public Vector2 Position => player.Position;

        bool Blocked(Vector2 p)
        {
            int n = Physics2D.OverlapCapsule(p, ProbeSize, CapsuleDirection2D.Horizontal, 0f, filter, hits);
            for (int i = 0; i < n; i++)
            {
                if (hits[i] != null && hits[i].GetComponentInParent<PlayerController>() == null) return true;
            }
            return false;
        }

        /// <summary>Returns waypoints from the player to any free cell within <paramref name="within"/> of target, or null.</summary>
        public List<Vector2> FindPath(Vector2 target, float within)
        {
            int w = Mathf.CeilToInt(bounds.width / Cell), h = Mathf.CeilToInt(bounds.height / Cell);
            var blocked = new sbyte[w * h]; // 0 unknown, 1 free, -1 blocked
            System.Func<int, int, bool> free = (x, y) =>
            {
                if (x < 0 || y < 0 || x >= w || y >= h) return false;
                int i = y * w + x;
                if (blocked[i] == 0) blocked[i] = (sbyte)(Blocked(CellCenter(x, y)) ? -1 : 1);
                return blocked[i] > 0;
            };

            var start = WorldToCell(player.Position);
            var parent = new Dictionary<int, int>();
            var queue = new Queue<Vector2Int>();
            queue.Enqueue(start);
            parent[start.y * w + start.x] = -1;
            blocked[start.y * w + start.x] = 1;

            var dirs = new[]
            {
                new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1),
                new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1)
            };

            while (queue.Count > 0)
            {
                var c = queue.Dequeue();
                if (Vector2.Distance(CellCenter(c.x, c.y), target) <= within)
                {
                    var path = new List<Vector2>();
                    int idx = c.y * w + c.x;
                    while (idx != -1)
                    {
                        path.Add(CellCenter(idx % w, idx / w));
                        idx = parent[idx];
                    }
                    path.Reverse();
                    return path;
                }

                foreach (var d in dirs)
                {
                    int nx = c.x + d.x, ny = c.y + d.y;
                    if (!free(nx, ny)) continue;
                    if (d.x != 0 && d.y != 0 && (!free(c.x + d.x, c.y) || !free(c.x, c.y + d.y))) continue;
                    int ni = ny * w + nx;
                    if (parent.ContainsKey(ni)) continue;
                    parent[ni] = c.y * w + c.x;
                    queue.Enqueue(new Vector2Int(nx, ny));
                }
            }
            return null;
        }

        Vector2 CellCenter(int x, int y) => new Vector2(bounds.xMin + (x + 0.5f) * Cell, bounds.yMin + (y + 0.5f) * Cell);

        Vector2Int WorldToCell(Vector2 p) =>
            new Vector2Int(Mathf.Clamp(Mathf.FloorToInt((p.x - bounds.xMin) / Cell), 0, Mathf.CeilToInt(bounds.width / Cell) - 1),
                           Mathf.Clamp(Mathf.FloorToInt((p.y - bounds.yMin) / Cell), 0, Mathf.CeilToInt(bounds.height / Cell) - 1));

        public bool CanReach(Vector2 target, float within) => FindPath(target, within) != null;

        public IEnumerator GoTo(Vector2 target, float within, string what)
        {
            var path = FindPath(target, within);
            Assert.IsNotNull(path, "No route from " + player.Position + " to " + what + " at " + target);

            float lastProgressTime = Time.time;
            float bestRemaining = float.MaxValue;
            for (int i = 0; i < path.Count; i++)
            {
                // skip waypoints we are already past, to cut corners smoothly
                if (i < path.Count - 1 && Vector2.Distance(player.Position, path[i]) < 0.5f) continue;
                while (Vector2.Distance(player.Position, path[i]) > 0.45f)
                {
                    GameInput.OverrideMove = (path[i] - player.Position).normalized;
                    yield return new WaitForFixedUpdate();

                    float remaining = Vector2.Distance(player.Position, path[path.Count - 1]);
                    if (remaining < bestRemaining - 0.2f) { bestRemaining = remaining; lastProgressTime = Time.time; }
                    Assert.Less(Time.time - lastProgressTime, 12f, "Explorer got stuck near " + player.Position + " while heading to " + what);
                }
            }
            GameInput.OverrideMove = Vector2.zero;
            yield return new WaitForSeconds(0.15f);
        }

        public IEnumerator Use(Interactable target)
        {
            Assert.IsNotNull(target, "Interactable missing");
            yield return GoTo(target.transform.position, Mathf.Max(0.9f, target.interactRadius * 0.6f), target.name);
            Assert.IsTrue(interactor.TryInteractWith(target), "Could not interact with " + target.name + " from " + player.Position);
            yield return new WaitForSeconds(0.3f);
        }

        public void Stop() => GameInput.OverrideMove = null;
    }
}
