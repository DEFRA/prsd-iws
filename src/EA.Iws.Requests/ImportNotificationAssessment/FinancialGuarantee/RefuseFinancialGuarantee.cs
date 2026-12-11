namespace EA.Iws.Requests.ImportNotificationAssessment.FinancialGuarantee
{
    using System;
    using Core.Authorization;
    using Core.Authorization.Permissions;

    [RequestAuthorization(ImportFinancialGuaranteePermissions.CanEditImportFinancialGuarantee)]
    public class RefuseFinancialGuarantee : FinancialGuaranteeDecisionRequest
    {
        public string Reason { get; private set; }

        // Parameter names must match the property names: the API rebuilds the request from JSON through this constructor.
        public RefuseFinancialGuarantee(Guid importNotificationId, DateTime decisionDate, string reason)
        {
            Reason = reason;
            DecisionDate = decisionDate;
            ImportNotificationId = importNotificationId;
        }
    }
}
