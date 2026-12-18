namespace EA.Iws.Domain.NotificationAssessment
{
    using Core.NotificationAssessment;

    public class AwaitingPaymentWorklistQueryResult
    {
        public AwaitingPaymentWorklistTableData[] PagedRows { get; set; }

        // Number of notifications matching the search filters
        public int TotalCount { get; set; }

        // Number of notifications awaiting payment before any search filter is applied.
        public int? AwaitingPaymentCount { get; set; }

        public int PageNumber { get; set; }
    }
}
