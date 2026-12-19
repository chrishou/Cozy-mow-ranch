namespace CozyMowRanch
{
    /// <summary>
    /// Compact UI labels kept in the exact ProductType numeric order.
    /// </summary>
    public static class RanchProductRules
    {
        private static readonly string[] ShortNames = { "草捆", "蛋", "糕", "毛", "衣", "奶", "酪" };

        public static string GetShortName(int productIndex)
        {
            return productIndex >= 0 && productIndex < ShortNames.Length ? ShortNames[productIndex] : "?";
        }
    }
}
