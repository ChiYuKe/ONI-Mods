using System;
using System.Collections.Generic;

namespace EternalDecay.Content.Utils
{
    internal static class CellSearch
    {
        private static readonly int[,] CardinalNeighbors =
        {
            { 0, 1 },
            { 1, 0 },
            { 0, -1 },
            { -1, 0 }
        };

        private static readonly int[,] SurroundingNeighbors =
        {
            { 0, 1 },
            { 1, 1 },
            { 1, 0 },
            { 1, -1 },
            { 0, -1 },
            { -1, -1 },
            { -1, 0 },
            { -1, 1 }
        };

        public static HashSet<int> CollectCellsBreadthFirst(int centerCell, Func<int, bool> canTraverse, int maxDistance)
        {
            HashSet<int> result = new HashSet<int>();
            if (!Grid.IsValidCell(centerCell) || canTraverse == null || maxDistance < 0 || !canTraverse(centerCell))
            {
                return result;
            }

            Queue<KeyValuePair<int, int>> pending = new Queue<KeyValuePair<int, int>>();
            HashSet<int> visited = new HashSet<int> { centerCell };
            result.Add(centerCell);
            pending.Enqueue(new KeyValuePair<int, int>(centerCell, 0));

            while (pending.Count > 0)
            {
                KeyValuePair<int, int> current = pending.Dequeue();
                if (current.Value >= maxDistance)
                {
                    continue;
                }

                for (int i = 0; i < CardinalNeighbors.GetLength(0); i++)
                {
                    int neighbor = Grid.OffsetCell(current.Key, CardinalNeighbors[i, 0], CardinalNeighbors[i, 1]);
                    if (!Grid.IsValidCell(neighbor) || !visited.Add(neighbor) || !canTraverse(neighbor))
                    {
                        continue;
                    }

                    result.Add(neighbor);
                    pending.Enqueue(new KeyValuePair<int, int>(neighbor, current.Value + 1));
                }
            }

            return result;
        }

        public static int FindReachableCell(int startCell, int maxDistance, Func<int, bool> canTraverse, Func<int, bool> isTarget)
        {
            if (!Grid.IsValidCell(startCell) || maxDistance < 0 || canTraverse == null || isTarget == null)
            {
                return Grid.InvalidCell;
            }

            Queue<KeyValuePair<int, int>> pending = new Queue<KeyValuePair<int, int>>();
            HashSet<int> visited = new HashSet<int> { startCell };
            pending.Enqueue(new KeyValuePair<int, int>(startCell, 0));

            while (pending.Count > 0)
            {
                KeyValuePair<int, int> current = pending.Dequeue();
                if (isTarget(current.Key))
                {
                    return current.Key;
                }

                if (current.Value >= maxDistance)
                {
                    continue;
                }

                for (int i = 0; i < SurroundingNeighbors.GetLength(0); i++)
                {
                    int neighbor = Grid.OffsetCell(current.Key, SurroundingNeighbors[i, 0], SurroundingNeighbors[i, 1]);
                    if (!Grid.IsValidCell(neighbor) || !visited.Add(neighbor) || !canTraverse(neighbor))
                    {
                        continue;
                    }

                    pending.Enqueue(new KeyValuePair<int, int>(neighbor, current.Value + 1));
                }
            }

            return Grid.InvalidCell;
        }
    }
}
