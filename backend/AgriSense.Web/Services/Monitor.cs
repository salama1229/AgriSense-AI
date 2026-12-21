using Microsoft.AspNetCore.SignalR;
using System.Globalization;

namespace AgriSense.Services;

public sealed class StationHub : Hub { }
public record Reading(long Time, double? Temperature, double? Humidity, double? Soil);
public record Snapshot(string State, Reading[] Rows, DateTimeOffset? Checked);
public interface IReadings { Snapshot For(string id); }

public sealed class StationMonitor(IHubContext<StationHub> hub, IServiceScopeFactory scopes) : BackgroundService, IReadings
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, Snapshot> states=new();
    public Snapshot For(string id)=>states.GetValueOrDefault(id,new Snapshot("setup",[],null));
    static double? Number(string? value) =>
        double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var n) && double.IsFinite(n) ? n : null;

    protected override async Task ExecuteAsync(CancellationToken stop)
    {
        if(Environment.GetEnvironmentVariable("AGRISENSE_TEST")=="1")return;
        var token = InfluxCloud.ReadToken;
        if (string.IsNullOrWhiteSpace(token)) return;
        
        var failures = 0;
        while (!stop.IsCancellationRequested)
        {
            try
            {
                using var scope=scopes.CreateScope();
                var ids=scope.ServiceProvider.GetRequiredService<AccessDb>().Devices.Where(d=>d.Enabled).Select(d=>d.Id).ToList();
                foreach(var id in states.Keys.Except(ids)) states.TryRemove(id,out _);
                foreach(var id in ids){
                try {
                var current=states.GetOrAdd(id,new Snapshot("error",[],null));
                var cache=new SortedDictionary<long,Reading>(current.Rows.ToDictionary(r=>r.Time));
                var now = DateTimeOffset.UtcNow;
                var cutoff = now.AddDays(-7).ToUnixTimeMilliseconds();
                var since = Math.Max(cutoff, (current.Checked ?? now.AddDays(-7)).AddMinutes(-5).ToUnixTimeMilliseconds());
                if (!System.Text.RegularExpressions.Regex.IsMatch(id, @"\A[a-zA-Z0-9_-]{1,80}\z")) continue;
                var flux = $"""
                    from(bucket: "AI")
                      |> range(start: time(v: {DateTimeOffset.FromUnixTimeMilliseconds(since):O}))
                      |> filter(fn: (r) => r._measurement == "environment" and r.device == "{id}")
                      |> filter(fn: (r) => r._field == "temperature" or r._field == "humidity" or r._field == "soil_raw")
                      |> pivot(rowKey: ["_time"], columnKey: ["_field"], valueColumn: "_value")
                      |> sort(columns: ["_time"], desc: true)
                      |> limit(n: 25000)
                    """;
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stop);
                timeout.CancelAfter(TimeSpan.FromSeconds(25));
                var batch = new List<Reading>();
                foreach (var row in await InfluxCloud.Query(flux, token, timeout.Token))
                    if (row.TryGetValue("_time", out var time) && DateTimeOffset.TryParse(time, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var measured))
                        batch.Add(new(measured.ToUnixTimeMilliseconds(), Number(row.GetValueOrDefault("temperature")), Number(row.GetValueOrDefault("humidity")), Number(row.GetValueOrDefault("soil_raw"))));
                foreach (var row in batch) cache[row.Time] = row;
                while (cache.Count > 25000 || cache.Count > 0 && cache.First().Key < cutoff)
                    cache.Remove(cache.First().Key);
                states[id] = new("ok", cache.Values.ToArray(), now);
                } catch(Exception error) when (!stop.IsCancellationRequested) {
                    states[id]=For(id) with {State="error"};
                    Console.Error.WriteLine("Station refresh failed ({0})",error.GetType().Name);
                }
                }
                failures = states.Values.Any(x=>x.State=="error") ? Math.Min(4,failures+1) : 0;
            }
            catch (Exception ex) when (!stop.IsCancellationRequested)
            {
                Console.Error.WriteLine("InfluxDB query failed ({0})", ex.GetType().Name);
                foreach(var pair in states) states[pair.Key]=pair.Value with {State="error"};
                failures = Math.Min(4, failures + 1);
            }
            await hub.Clients.All.SendAsync("Sync", stop);
            await Task.Delay(TimeSpan.FromSeconds(20 << failures), stop);
        }
    }
}
