namespace EA.Iws.Core.NotificationAssessment
{
    using System;

    public class AwaitingPaymentWorklistRow
    {
        public Guid NotificationId { get; set; }

        public bool IsImport { get; set; }

        public string NotificationNumber { get; set; }

        public string Notifier { get; set; }

        public DateTimeOffset DateSubmitted { get; set; }

        public decimal NotificationCharge { get; set; }

        public decimal AmountPaid { get; set; }

        public int TotalCount { get; set; }

        public int AwaitingPaymentCount { get; set; }

        public int PageNumber { get; set; }
    }
}
