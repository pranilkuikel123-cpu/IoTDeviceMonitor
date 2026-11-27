namespace IoTDeviceMonitor.Algorithms;

/// <summary>Sorting written by hand. Both methods return a new list and leave the input alone.</summary>
public static class SortAlgorithms
{
    /// <summary>Splits in half, sorts each half, then merges them. O(n log n) and stable.</summary>
    public static List<T> MergeSort<T>(IReadOnlyList<T> items, IComparer<T> comparer)
    {
        T[] values = items.ToArray();
        Sort(values, new T[values.Length], 0, values.Length - 1, comparer);
        return new List<T>(values);
    }

    private static void Sort<T>(T[] values, T[] buffer, int left, int right, IComparer<T> comparer)
    {
        if (left >= right) return;
        int middle = left + (right - left) / 2;
        Sort(values, buffer, left, middle, comparer);
        Sort(values, buffer, middle + 1, right, comparer);

        int i = left, j = middle + 1, k = left;
        while (i <= middle && j <= right)
        {
            // "<=" takes the left item on a tie, which keeps equal items in their original order.
            buffer[k++] = comparer.Compare(values[i], values[j]) <= 0 ? values[i++] : values[j++];
        }
        while (i <= middle) buffer[k++] = values[i++];
        while (j <= right) buffer[k++] = values[j++];
        Array.Copy(buffer, left, values, left, right - left + 1);
    }

    /// <summary>Inserts each item into its place among those before it. O(n²), here for comparison.</summary>
    public static List<T> InsertionSort<T>(IReadOnlyList<T> items, IComparer<T> comparer)
    {
        var list = new List<T>(items);
        for (int i = 1; i < list.Count; i++)
        {
            T current = list[i];
            int j = i - 1;
            while (j >= 0 && comparer.Compare(list[j], current) > 0)
            {
                list[j + 1] = list[j];
                j--;
            }
            list[j + 1] = current;
        }
        return list;
    }
}
