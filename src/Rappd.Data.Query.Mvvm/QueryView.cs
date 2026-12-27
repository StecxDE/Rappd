using System.ComponentModel;

namespace Rappd.Data.Query;

public class QueryView<TQueryable, TFilters, TProjection>(
    Func<IQueryable<TQueryable, TFilters>.Query, Task<IQueryable<TQueryable, TFilters>.Query.Result>> loadAsync,
    Func<TQueryable[], IEnumerable<TProjection>> project,
    Action<TFilters>? configure = null
) : INotifyPropertyChanged
    where TQueryable : IQueryable<TQueryable, TFilters>
    where TFilters : IQueryable<TQueryable, TFilters>.PropertyFilters, new()
{
    public event PropertyChangedEventHandler? PropertyChanged;
    protected void InvokePropertyChanged(string property)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));

    private readonly IQueryable<TQueryable, TFilters>.Query _query = CreateQuery(configure);

    /*
     * Query
     */
    public int Page { get => _query.Pagination.Page; private set { _query.Pagination.Page = value; InvokePropertyChanged(nameof(Page)); } }
    public int PageSize { get => _query.Pagination.Size; private set { _query.Pagination.Size = value; InvokePropertyChanged(nameof(PageSize)); } }
    public string? Search { get => _query.Search; set { _query.Search = value; InvokePropertyChanged(nameof(Search)); Page = 0; } }
    // ToDo: improve
    public TFilters Filters { get => _query.Filters; }

    /*
     * Result
     */
    public IEnumerable<TProjection> Result { get; private set { field = value; InvokePropertyChanged(nameof(Result)); } } = [];
    public long Start { get; private set { field = value; InvokePropertyChanged(nameof(Start)); } } = 0;
    public long End { get; private set { field = value; InvokePropertyChanged(nameof(End)); } } = 0;
    public long TotalCount { get; private set { field = value; InvokePropertyChanged(nameof(TotalCount)); } } = 0;

    /*
     * Functions
     */
    public Func<IQueryable<TQueryable, TFilters>.Query, Task<IQueryable<TQueryable, TFilters>.Query.Result>> LoadAsync { get; } = loadAsync;
    public Func<TQueryable[], IEnumerable<TProjection>> Project { get; } = project;

    private static readonly TimeSpan _debounce = TimeSpan.FromMilliseconds(500);
    private CancellationTokenSource? _reloadDebounceCts;

    private static IQueryable<TQueryable, TFilters>.Query CreateQuery(Action<TFilters>? configure)
    {
        var query = new IQueryable<TQueryable, TFilters>.Query();
        configure?.Invoke(query.Filters);
        return query;
    }

    public async void BeginReload()
    {
        var cts = new CancellationTokenSource();
        var previous = Interlocked.Exchange(ref _reloadDebounceCts, cts);
        previous?.Cancel();
        previous?.Dispose();

        try
        {
            await Task.Delay(_debounce, cts.Token);
        }
        catch (OperationCanceledException)
        {
            // A newer call superseded this one; skip execution.
            return;
        }

        await ReloadAsync();
    }
    public async Task ReloadAsync()
    {
        var result = await LoadAsync(_query);
        Result = Project(result.Items);
        TotalCount = result.TotalCount;

        Start = (Page * PageSize) - PageSize + Math.Min(1, TotalCount);
        End = Math.Min(Page * PageSize, TotalCount);
    }

    public async Task PreviousPageAsync()
    {
        if (Page > 1)
        {
            Page--;
            await ReloadAsync();
        }
    }
    public async Task NextPageAsync()
    {
        if(End < TotalCount)
        {
            Page++;
            await ReloadAsync();
        }
    }
    public async Task PageAsync(int page)
    {
        var lastPage = (int)Math.Max(1, Math.Ceiling((double)TotalCount / PageSize));

        if (page < 1)
            Page = 1;
        else if (page > lastPage)
            Page = lastPage;
        else
            Page = page;

        await ReloadAsync();
    }
}

public class QueryView<TQueryable, TFilters>(
    Func<IQueryable<TQueryable, TFilters>.Query, Task<IQueryable<TQueryable, TFilters>.Query.Result>> loadAsync,
    Action<TFilters>? configure = null
) : QueryView<TQueryable, TFilters, TQueryable>(loadAsync, static i => i, configure)
    where TQueryable : IQueryable<TQueryable, TFilters>
    where TFilters : IQueryable<TQueryable, TFilters>.PropertyFilters, new()
{ }
