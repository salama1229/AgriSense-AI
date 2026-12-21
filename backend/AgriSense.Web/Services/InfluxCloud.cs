using System.Net.Http.Headers;
using System.Text;
using Microsoft.VisualBasic.FileIO;

namespace AgriSense.Services;

internal static class InfluxCloud
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(25) };
    private const string Url = "https://us-east-1-1.aws.cloud2.influxdata.com/api/v2/query?org=1f19f4fedfdbb282";

    internal static string? ReadToken => Environment.GetEnvironmentVariable("INFLUXDB_READ_TOKEN")
        ?? Environment.GetEnvironmentVariable("INFLUXDB_READ_TOKEN", EnvironmentVariableTarget.User);

    internal static async Task<List<Dictionary<string, string>>> Query(string flux, string token, CancellationToken cancel)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, Url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Token", token);
        request.Headers.Accept.ParseAdd("application/csv");
        request.Content = new StringContent(flux, Encoding.UTF8, "application/vnd.flux");
        using var response = await Client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancel);
        response.EnsureSuccessStatusCode();
        await using var stream = await response.Content.ReadAsStreamAsync(cancel);
        using var parser = new TextFieldParser(stream);
        parser.TextFieldType = FieldType.Delimited;
        parser.SetDelimiters(",");
        parser.HasFieldsEnclosedInQuotes = true;
        var rows = new List<Dictionary<string, string>>();
        string[]? header = null;
        while (!parser.EndOfData)
        {
            cancel.ThrowIfCancellationRequested();
            var fields = parser.ReadFields();
            if (fields is null || fields.Length == 0 || fields[0].StartsWith('#')) continue;
            if (fields.Contains("_time") || fields.Contains("device") && fields.Contains("_value"))
            {
                header = fields;
                continue;
            }
            if (header is null || fields.Length != header.Length) continue;
            var row = new Dictionary<string, string>(StringComparer.Ordinal);
            for (var i = 0; i < header.Length; i++) row[header[i]] = fields[i];
            rows.Add(row);
        }
        return rows;
    }
}
