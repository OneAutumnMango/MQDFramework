using System.Linq;
using MQDFramework.Diagnostics;
using Xunit;

namespace MQDFramework.Tests.Diagnostics
{
    public class PatchReportTests
    {
        [Fact]
        public void Counts_applied_and_failed_results()
        {
            var report = new PatchReport();
            Assert.Equal(0, report.AppliedCount);
            Assert.Equal(0, report.FailedCount);
            Assert.Empty(report.Results);

            report.Add(new PatchResult("A", true));
            report.Add(new PatchResult("B", false, "boom"));
            report.Add(new PatchResult("C", true));

            Assert.Equal(2, report.AppliedCount);
            Assert.Equal(1, report.FailedCount);
            Assert.Equal(new[] { "A", "B", "C" }, report.Results.Select(r => r.Name).ToArray());
            Assert.Equal("boom", report.Results[1].Error);
            Assert.Null(report.Results[0].Error);
            Assert.True(report.Results[0].Applied);
            Assert.False(report.Results[1].Applied);
        }

        [Fact]
        public void Add_null_is_ignored()
        {
            var report = new PatchReport();
            report.Add(null);

            Assert.Empty(report.Results);
            Assert.Equal(0, report.AppliedCount);
            Assert.Equal(0, report.FailedCount);
        }
    }
}
