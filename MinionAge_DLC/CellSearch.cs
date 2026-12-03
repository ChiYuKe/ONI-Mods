using System;
using System.Collections.Generic;

namespace MinionAge_DLC
{
    internal static class CellSearch
    {
        private static readonly int[,] Neighbors =
        {
            { 0, 1 },
            { 1, 0 },
            { 0, -1 },
            { -1, 0 }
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

                for (int i = 0; i < Neighbors.GetLength(0); i++)
                {
                    int neighbor = Grid.OffsetCell(current.Key, Neighbors[i, 0], Neighbors[i, 1]);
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
    }
}
