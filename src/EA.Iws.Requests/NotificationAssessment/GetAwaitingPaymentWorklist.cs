namespace EA.Iws.Requests.NotificationAssessment
{
    using Core.Authorization;
    using Core.Authorization.Permissions;
    using Core.NotificationAssessment;
    using Prsd.Core.Mediator;

    // Covers import and export notifications; the import permission is used because it is internal-only
    [RequestAuthorization(ImportNotificationPermissions.CanReadImportNotificationAssessment)]
    public class GetAwaitingPaymentWorklist : IRequest<AwaitingPaymentWorklistResult>
    {
        public string NotificationNumber { get; set; }

        public string Notifier { get; set; }

        public decimal? NotificationCharge { get; set; }

        public int PageNumber { get; set; }
    }
}
