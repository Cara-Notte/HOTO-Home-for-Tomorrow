using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hoto
{
    internal sealed class HotoClickPath
    {
        private const float CellSize = .16f;
        private const float SnapDistance = 1.25f;
        private const float ArrivalDistance = .012f;
        private const float StallTime = .2f;
        private static readonly Vector2Int[] Neighbors =
        {
            new(-1, 0), new(1, 0), new(0, -1), new(0, 1),
            new(-1, -1), new(-1, 1), new(1, -1), new(1, 1)
        };

        private struct Node
        {
            public float Cost;
            public int Parent;
            public bool Closed;
        }

        private readonly Rigidbody2D body;
        private readonly Vector2 footprintOffset, clearanceSize, contactSize;
        private readonly List<Collider2D> overlaps = new(8);
        private readonly List<Collider2D> startContacts = new(4);
        private readonly List<RaycastHit2D> hits = new(8);
        private readonly SortedSet<(float priority, int index)> frontier = new();
        private readonly List<Vector2> waypoints = new();
        private ContactFilter2D filter;
        private Node[] nodes = Array.Empty<Node>();
        private Rect bounds;
        private int columns, rows, nextWaypoint;
        private Vector2 destination, previousPosition, previousStep;
        private float stalled;
        private bool replanned;

        public HotoClickPath(Rigidbody2D body, BoxCollider2D footprint)
        {
            this.body = body;
            footprintOffset = footprint.offset;
            clearanceSize = footprint.size + Vector2.one * .05f;
            contactSize = footprint.size - Vector2.one * .02f;
        }

        public void SetDestination(Vector2 target, Rect walkableBounds)
        {
            bounds = walkableBounds;
            destination = target;
            replanned = false;
            FindPath(body.position);
        }

        public void Cancel()
        {
            waypoints.Clear();
            nextWaypoint = 0;
            previousStep = Vector2.zero;
            stalled = 0;
        }

        public Vector2 Step(float maxDistance, float deltaTime)
        {
            if (nextWaypoint >= waypoints.Count) return Vector2.zero;
            Vector2 position = body.position;
            if (previousStep != Vector2.zero)
            {
                float progress = Vector2.Dot(position - previousPosition, previousStep.normalized);
                stalled = progress < previousStep.magnitude * .2f ? stalled + deltaTime : 0;
                if (stalled >= StallTime)
                {
                    // A collider can move into the route while the child is walking.
                    if (replanned) Cancel();
                    else
                    {
                        replanned = true;
                        FindPath(position);
                    }
                }
            }

            while (nextWaypoint < waypoints.Count &&
                   (waypoints[nextWaypoint] - position).sqrMagnitude <= ArrivalDistance * ArrivalDistance)
                nextWaypoint++;

            if (nextWaypoint >= waypoints.Count) return Vector2.zero;
            previousPosition = position;
            previousStep = Vector2.ClampMagnitude(waypoints[nextWaypoint] - position, maxDistance);
            return previousStep;
        }

        private void FindPath(Vector2 start)
        {
            Cancel();
            Physics2D.SyncTransforms();
            filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(Physics2D.GetLayerCollisionMask(body.gameObject.layer));

            // Keyboard movement may leave the child inside the extra clearance of a wall.
            Physics2D.OverlapBox(start + footprintOffset, clearanceSize, 0, filter, startContacts);
            if (CanStand(destination) && CanTravel(start, destination, fromStart: true))
            {
                waypoints.Add(destination);
                return;
            }

            columns = Mathf.FloorToInt(bounds.width / CellSize) + 1;
            rows = Mathf.FloorToInt(bounds.height / CellSize) + 1;
            if (!TryFindGoal(out Vector2 goal)) return;

            int count = columns * rows;
            if (nodes.Length < count) nodes = new Node[count];
            Array.Fill(nodes, new Node { Cost = float.PositiveInfinity, Parent = -1 }, 0, count);
            frontier.Clear();

            Vector2Int startCell = GetCell(start);
            for (int y = Mathf.Max(0, startCell.y - 2); y <= Mathf.Min(rows - 1, startCell.y + 2); y++)
            {
                for (int x = Mathf.Max(0, startCell.x - 2); x <= Mathf.Min(columns - 1, startCell.x + 2); x++)
                {
                    int index = x + y * columns;
                    Vector2 point = GetPoint(index);
                    if (CanStand(point) && CanTravel(start, point, fromStart: true))
                        OpenNode(index, -1, Vector2.Distance(start, point), Vector2.Distance(point, goal));
                }
            }

            int closest = -1;
            float closestDistance = SnapDistance * SnapDistance;
            while (frontier.Count > 0)
            {
                var next = frontier.Min;
                frontier.Remove(next);
                int index = next.index;
                nodes[index].Closed = true;
                Vector2 point = GetPoint(index);
                if ((goal - point).sqrMagnitude <= 4 * CellSize * CellSize &&
                    CanTravel(point, goal))
                {
                    BuildRoute(start, index, goal);
                    return;
                }

                float distance = (destination - point).sqrMagnitude;
                if (distance < closestDistance)
                {
                    closestDistance = distance;
                    closest = index;
                }

                int x = index % columns, y = index / columns;
                foreach (Vector2Int offset in Neighbors)
                {
                    int nx = x + offset.x, ny = y + offset.y;
                    if (nx < 0 || nx >= columns || ny < 0 || ny >= rows) continue;
                    int neighbor = nx + ny * columns;
                    if (nodes[neighbor].Closed) continue;
                    Vector2 neighborPoint = GetPoint(neighbor);
                    float cost = nodes[index].Cost + Vector2.Distance(point, neighborPoint);
                    if (cost >= nodes[neighbor].Cost || !CanStand(neighborPoint) ||
                        !CanTravel(point, neighborPoint)) continue;
                    OpenNode(neighbor, index, cost, Vector2.Distance(neighborPoint, goal));
                }
            }

            if (closest >= 0) BuildRoute(start, closest, GetPoint(closest));
        }

        private bool TryFindGoal(out Vector2 goal)
        {
            goal = destination;
            if (CanStand(goal)) return true;

            Vector2Int cell = GetCell(destination);
            int radius = Mathf.CeilToInt(SnapDistance / CellSize);
            float bestDistance = SnapDistance * SnapDistance;
            bool found = false;
            for (int y = Mathf.Max(0, cell.y - radius); y <= Mathf.Min(rows - 1, cell.y + radius); y++)
            {
                for (int x = Mathf.Max(0, cell.x - radius); x <= Mathf.Min(columns - 1, cell.x + radius); x++)
                {
                    Vector2 point = GetPoint(x + y * columns);
                    float distance = (point - destination).sqrMagnitude;
                    if (distance >= bestDistance || !CanStand(point)) continue;
                    bestDistance = distance;
                    goal = point;
                    found = true;
                }
            }
            return found;
        }

        private void OpenNode(int index, int parent, float cost, float estimate)
        {
            if (!float.IsPositiveInfinity(nodes[index].Cost))
                frontier.Remove((nodes[index].Cost + estimate, index));
            nodes[index] = new Node { Cost = cost, Parent = parent };
            frontier.Add((cost + estimate, index));
        }

        private void BuildRoute(Vector2 start, int lastNode, Vector2 goal)
        {
            if (goal != GetPoint(lastNode)) waypoints.Add(goal);
            for (int node = lastNode; node >= 0; node = nodes[node].Parent)
                waypoints.Add(GetPoint(node));
            waypoints.Reverse();

            // Remove grid turns only when the whole footprint can clear the shortcut.
            int kept = 0;
            for (int i = 0; i < waypoints.Count; i++)
            {
                Vector2 from = kept == 0 ? start : waypoints[kept - 1];
                while (i + 1 < waypoints.Count && CanTravel(from, waypoints[i + 1], fromStart: kept == 0)) i++;
                waypoints[kept++] = waypoints[i];
            }
            waypoints.RemoveRange(kept, waypoints.Count - kept);
        }

        private Vector2Int GetCell(Vector2 point)
        {
            Vector2 local = (point - bounds.min) / CellSize;
            return new Vector2Int(Mathf.Clamp(Mathf.RoundToInt(local.x), 0, columns - 1),
                Mathf.Clamp(Mathf.RoundToInt(local.y), 0, rows - 1));
        }

        private Vector2 GetPoint(int index) =>
            bounds.min + new Vector2(index % columns, index / columns) * CellSize;

        private bool CanStand(Vector2 point)
        {
            Physics2D.OverlapBox(point + footprintOffset, clearanceSize, 0, filter, overlaps);
            foreach (Collider2D collider in overlaps)
                if (collider.attachedRigidbody != body) return false;
            return true;
        }

        private bool CanTravel(Vector2 from, Vector2 to, bool fromStart = false)
        {
            Vector2 delta = to - from;
            float distance = delta.magnitude;
            if (distance < .001f) return true;
            Vector2 origin = from + footprintOffset;
            Vector2 direction = delta / distance;
            bool leavingContact = false;
            Physics2D.BoxCast(origin, clearanceSize, 0, direction, filter, hits, distance);
            foreach (RaycastHit2D hit in hits)
            {
                if (hit.collider.attachedRigidbody == body) continue;
                if (!fromStart || hit.distance > 0 || !startContacts.Contains(hit.collider)) return false;
                leavingContact = true;
            }

            if (!leavingContact) return true;
            // Relax clearance only for colliders touching the starting footprint.
            Physics2D.BoxCast(origin, contactSize, 0, direction, filter, hits, distance);
            foreach (RaycastHit2D hit in hits)
                if (hit.collider.attachedRigidbody != body) return false;
            return true;
        }
    }
}
