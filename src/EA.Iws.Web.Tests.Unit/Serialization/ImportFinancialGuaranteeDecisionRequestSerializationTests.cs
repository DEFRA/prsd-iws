namespace EA.Iws.Web.Tests.Unit.Serialization
{
    using System;
    using Newtonsoft.Json;
    using Requests.ImportNotificationAssessment.FinancialGuarantee;
    using Xunit;

    /// <summary>
    /// Requests are serialised by the web site and rebuilt by the API through their constructor,
    /// so a constructor parameter whose name does not match its property is silently lost.
    /// </summary>
    public class ImportFinancialGuaranteeDecisionRequestSerializationTests
    {
        private static readonly Guid ImportNotificationId = new Guid("5A0D4C4E-5B5B-4D0F-9A39-0A1D1B0C7E11");
        private static readonly DateTime DecisionDate = new DateTime(2026, 11, 26);

        [Fact]
        public void ApproveFinancialGuarantee_RoundTrip_KeepsAllValues()
        {
            var result = RoundTrip(new ApproveFinancialGuarantee(ImportNotificationId, DecisionDate, "ref"));

            Assert.Equal(ImportNotificationId, result.ImportNotificationId);
            Assert.Equal(DecisionDate, result.DecisionDate);
            Assert.Equal("ref", result.Reference);
        }

        [Fact]
        public void RefuseFinancialGuarantee_RoundTrip_KeepsAllValues()
        {
            var result = RoundTrip(new RefuseFinancialGuarantee(ImportNotificationId, DecisionDate, "reason"));

            Assert.Equal(ImportNotificationId, result.ImportNotificationId);
            Assert.Equal(DecisionDate, result.DecisionDate);
            Assert.Equal("reason", result.Reason);
        }

        [Fact]
        public void ReleaseFinancialGuarantee_RoundTrip_KeepsAllValues()
        {
            var result = RoundTrip(new ReleaseFinancialGuarantee(ImportNotificationId, DecisionDate));

            Assert.Equal(ImportNotificationId, result.ImportNotificationId);
            Assert.Equal(DecisionDate, result.DecisionDate);
        }

        private static T RoundTrip<T>(T request)
        {
            return (T)JsonConvert.DeserializeObject(JsonConvert.SerializeObject(request), typeof(T));
        }
    }
}
