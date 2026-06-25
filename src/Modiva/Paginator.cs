using System.Runtime.CompilerServices;

namespace Modiva;

/// <summary>
/// Auto-pager: lazily walks every page of a list endpoint by incrementing
/// <c>page</c> until <c>page &gt;= totalPages</c>. Endpoints that return a bare
/// <c>{ data }</c> (no <c>meta</c>) yield a single page.
/// </summary>
internal static class Paginator
{
    public static async IAsyncEnumerable<T> PaginateAsync<T>(
        HttpTransport http,
        string path,
        IReadOnlyDictionary<string, string?>? baseQuery,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var page = 1;
        while (true)
        {
            var query = new Dictionary<string, string?>();
            if (baseQuery is not null)
                foreach (var (k, v) in baseQuery) query[k] = v;
            query["page"] = page.ToString();

            var env = await http.RequestEnvelopeAsync<IReadOnlyList<T>>(
                HttpMethod.Get, path, new RequestOptions { Query = query }, cancellationToken)
                .ConfigureAwait(false);

            var items = env.Data ?? Array.Empty<T>();
            foreach (var item in items)
                yield return item;

            var meta = env.Meta;
            if (meta is null || page >= meta.TotalPages || items.Count == 0)
                yield break;

            page++;
        }
    }
}
