namespace EA.Iws.Core.NotificationAssessment
{
    using System.Collections.Generic;

    public class AwaitingPaymentWorklistResult
    {
        public IList<AwaitingPaymentWorklistTableData> Results { get; set; }

        // Number of notifications matching the search filters
        public int TotalCount { get; set; }

        // Number of notifications awaiting payment before any search filter is applied
        public int AwaitingPaymentCount { get; set; }

        public int PageNumber { get; set; }

        public int PageSize { get; set; }

        public AwaitingPaymentWorklistResult()
        {
            Results = new List<AwaitingPaymentWorklistTableData>();
        }
    }
}
