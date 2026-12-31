namespace EA.Iws.Requests.ImportNotificationAssessment.FinancialGuarantee
{
    using System;
    using Core.Authorization;
    using Core.Authorization.Permissions;

    [RequestAuthorization(ImportFinancialGuaranteePermissions.CanEditImportFinancialGuarantee)]
    public class ReleaseFinancialGuarantee : FinancialGuaranteeDecisionRequest
    {
        // Parameter names must match the property names: the API rebuilds the request from JSON through this constructor.
        public ReleaseFinancialGuarantee(Guid importNotificationId, DateTime decisionDate)
        {
            DecisionDate = decisionDate;
            ImportNotificationId = importNotificationId;
        }
    }
}
