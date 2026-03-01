using System.Text.Json;
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();
var comments = new List<Comment>();
var progress = new ProgressCounter {value = 0};
var httpClient = new HttpClient 
{ 
    Timeout = TimeSpan.FromSeconds(10) 
};

app.MapGet("/", async () => {
    await MainMetod(500);
    var top = parce(comments);
    top.ForEach(t => Console.WriteLine(t));
});

app.Run();

async Task<string> FetchDataAsync(int id, CancellationToken cancellationToken, int maxTries = 3)
{
    for(int i = 0; i < maxTries; i++){
        try{
            cancellationToken.ThrowIfCancellationRequested();
            string url = $"https://jsonplaceholder.typicode.com/comments/{id}";
            
            return await httpClient.GetStringAsync(url, cancellationToken);
        }
        catch
        {
            if(i == maxTries-1) throw;
            await Task.Delay(500, cancellationToken);
        }
    }
    return null;
}

async Task MainMetod(int totalTasks)
{
    using SemaphoreSlim semaphore = new SemaphoreSlim(20);
    var tasks = new List<Task>();
    using var cts = new CancellationTokenSource();
    CancellationToken token = cts.Token;
    Console.CancelKeyPress += (s, e) =>
    {
        Console.WriteLine("Canceling..");
        cts.Cancel();
        e.Cancel = true;
    };

    for(int i = 1; i <= totalTasks; i++)
    {
        tasks.Add(ProcessDataAsync(i, semaphore, totalTasks, progress, token));
    }

    try
    {
        await Task.WhenAll(tasks);
    }
    catch(OperationCanceledException)
    {
        Console.WriteLine("Operation canceled");
    }

}

async Task ProcessDataAsync(int id, SemaphoreSlim semaphore, int total, ProgressCounter progress, CancellationToken token)
{
    await semaphore.WaitAsync();

    try
    {
        token.ThrowIfCancellationRequested();
        var data = await FetchDataAsync(id, token, 3);

        var comment = JsonSerializer.Deserialize<Comment>(data);
        int current = Interlocked.Increment(ref progress.value);
        comments.Add(comment);
        if (current % 50 == 0 || current == total)
        {
            Console.WriteLine($"Progress: {current}/{total} ({current * 100 / total}%)");
        }
    }
    catch (OperationCanceledException)
    {
        Console.WriteLine("Operation canceled");
    }
    finally
    {
        semaphore.Release();
    }
}

List<string> parce(List<Comment> comments)
{
    return comments
    .SelectMany(c => c.Body.ToLower().Split(' ', ';', ':', '.', '-', ',', '!', '?'))
    .Where(w => w.Length > 3)
    .GroupBy(w => w)
    .Select(g => new { 
        Word = g.Key, 
        Count = g.Count()
    })
    .OrderByDescending(x => x.Count) 
    .Take(10)
    .Select(x => $"{x.Word}: {x.Count}")
    .ToList();
}



