namespace AgriSense.Services;

public record Sensor(string Arabic, string English, string Unit, string Source);
public interface IStationService
{
    IReadOnlyList<Sensor> Sensors { get; }
}

public sealed class StationService : IStationService
{
    public IReadOnlyList<Sensor> Sensors { get; } = [
        new("حرارة الهواء", "Air temperature", "°C", "DHT11"),
        new("رطوبة الهواء", "Air humidity", "%", "DHT11"),
        new("قراءة التربة الخام", "Raw soil reading", "ADC", "LM393")
    ];
}
