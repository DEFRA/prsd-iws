namespace EA.Iws.Requests.NotificationAssessment
{
    using Core.Authorization;
    using Core.Authorization.Permissions;
    using Prsd.Core.Mediator;

    // Covers import and export notifications; the import permission is used because it is internal-only
    [RequestAuthorization(ImportNotificationPermissions.CanReadImportNotificationAssessment)]
    public class GetAwaitingPaymentWorklistCount : IRequest<int>
    {
    }
}
