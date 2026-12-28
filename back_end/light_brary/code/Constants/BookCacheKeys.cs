using Microsoft.Extensions.Caching.Distributed;

namespace light_brary.Constants
{
    public static class BookCacheKeys
    {
        private const string PagedVersionKey = "books:paged:version";

        public static async Task<string> GetPagedVersionAsync(IDistributedCache cache)
        {
            var version = await cache.GetStringAsync(PagedVersionKey);
            if (!string.IsNullOrWhiteSpace(version))
                return version;

            version = Guid.NewGuid().ToString("N");
            await cache.SetStringAsync(PagedVersionKey, version);
            return version;
        }

        public static Task InvalidatePagedAsync(IDistributedCache cache)
        {
            return cache.SetStringAsync(PagedVersionKey, Guid.NewGuid().ToString("N"));
        }

        public static string Paged(
            string version,
            int pageNumber,
            int pageSize,
            string? keyword,
            Guid? categoryId,
            string? author,
            bool? onlyAvailable,
            string sortBy)
        {
            return string.Join(
                ':',
                "books",
                "paged",
                version,
                pageNumber,
                pageSize,
                Normalize(keyword),
                categoryId?.ToString() ?? "",
                Normalize(author),
                onlyAvailable?.ToString() ?? "",
                sortBy);
        }

        private static string Normalize(string? value)
        {
            return string.IsNullOrWhiteSpace(value)
                ? ""
                : Uri.EscapeDataString(value.Trim().ToLowerInvariant());
        }
    }
}
