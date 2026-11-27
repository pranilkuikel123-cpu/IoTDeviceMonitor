namespace IoTDeviceMonitor.Algorithms;

public static class SearchAlgorithms
{
    /// <summary>Checks every item in turn and returns all matches. O(n), no sorting needed.</summary>
    public static List<T> LinearSearch<T>(IReadOnlyList<T> items, Predicate<T> match)
    {
        var results = new List<T>();
        for (int i = 0; i < items.Count; i++)
        {
            if (match(items[i])) results.Add(items[i]);
        }
        return results;
    }

    /// <summary>
    /// Binary search for the first position whose key is not less than <paramref name="key"/>. O(log n).
    /// The items must already be sorted by the same key in ordinal order.
    /// </summary>
    public static int LowerBound<T>(IReadOnlyList<T> sorted, string key, Func<T, string> keyOf)
    {
        int low = 0;
        int high = sorted.Count;
        while (low < high)
        {
            int middle = low + (high - low) / 2;
            if (string.CompareOrdinal(keyOf(sorted[middle]), key) < 0)
                low = middle + 1; // too small: the answer is to the right
            else
                high = middle;    // could be the answer: keep it and look left
        }
        return low;
    }
}
