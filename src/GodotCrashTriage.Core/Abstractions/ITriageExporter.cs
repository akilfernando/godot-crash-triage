using GodotCrashTriage.Core.Models;

namespace GodotCrashTriage.Core.Abstractions;

public interface ITriageExporter
{
    string ExportToJson(TriageSummary summary);
    string ExportToSummaryText(TriageSummary summary);
}
