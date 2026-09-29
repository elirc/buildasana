using BuildAsana.Domain.Common;

namespace BuildAsana.Domain.Work;

public sealed class Goal : Entity
{
    public Goal(string title, string metricName, decimal targetValue, Guid ownerId)
    {
        Title = string.IsNullOrWhiteSpace(title) ? throw new ArgumentException("Goal title is required.", nameof(title)) : title.Trim();
        MetricName = string.IsNullOrWhiteSpace(metricName) ? throw new ArgumentException("Metric name is required.", nameof(metricName)) : metricName.Trim();
        TargetValue = targetValue;
        OwnerId = ownerId;
    }

    public string Title { get; private set; }
    public string MetricName { get; private set; }
    public decimal CurrentValue { get; private set; }
    public decimal TargetValue { get; private set; }
    public Guid OwnerId { get; private set; }
    public decimal Progress => TargetValue <= 0 ? 0 : Math.Clamp(CurrentValue / TargetValue, 0, 1);

    public void RecordProgress(decimal value)
    {
        CurrentValue = value;
        Touch();
    }
}
