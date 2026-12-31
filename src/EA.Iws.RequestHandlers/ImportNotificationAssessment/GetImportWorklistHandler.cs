namespace EA.Iws.RequestHandlers.ImportNotificationAssessment
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Core.ImportNotificationAssessment;
    using Domain;
    using Domain.ImportNotification;
    using Domain.ImportNotificationAssessment;
    using Domain.ImportNotificationAssessment.Decision;
    using EA.Iws.Core.ImportNotificationMovements;
    using Prsd.Core;
    using Prsd.Core.Domain;
    using Prsd.Core.Mediator;
    using Requests.ImportNotificationAssessment;

    internal class GetImportWorklistHandler : IRequestHandler<GetImportWorklist, ImportWorklistResult>
    {
        private const int PageSize = 25;
        private const string DaysRemainingNotApplicable = "N/A";

        private readonly IImportWorklistRepository worklistRepository;
        private readonly IImportNotificationAssessmentRepository importNotificationAssessmentRepository;
        private readonly IImportNotificationRepository importNotificationRepository;
        private readonly IWorkingDayCalculator workingDayCalculator;
        private readonly IInternalUserRepository internalUserRepository;
        private readonly IUserContext userContext;
        private readonly DecisionRequiredBy decisionRequiredByCalculator;
        private readonly DaysRemainingCalculator daysRemainingCalculator;

        public GetImportWorklistHandler(
            IImportWorklistRepository worklistRepository,
            IImportNotificationAssessmentRepository importNotificationAssessmentRepository,
            IImportNotificationRepository importNotificationRepository,
            IWorkingDayCalculator workingDayCalculator,
            IInternalUserRepository internalUserRepository,
            IUserContext userContext,
            DecisionRequiredBy decisionRequiredByCalculator,
            DaysRemainingCalculator daysRemainingCalculator)
        {
            this.worklistRepository = worklistRepository;
            this.importNotificationAssessmentRepository = importNotificationAssessmentRepository;
            this.importNotificationRepository = importNotificationRepository;
            this.workingDayCalculator = workingDayCalculator;
            this.internalUserRepository = internalUserRepository;
            this.userContext = userContext;
            this.decisionRequiredByCalculator = decisionRequiredByCalculator;
            this.daysRemainingCalculator = daysRemainingCalculator;
        }

        public async Task<ImportWorklistResult> HandleAsync(GetImportWorklist message)
        {
            var internalUser = await internalUserRepository.GetByUserId(userContext.UserId);

            var pageNumber = message.PageNumber < 1 ? 1 : message.PageNumber;

            var queryResult = await worklistRepository.GetByCompetentAuthority(
                internalUser.CompetentAuthority,
                message.NotificationNumber,
                message.Officer,
                message.Statuses,
                pageNumber,
                PageSize);

            var tableRows = new List<ImportWorklistTableData>();
            foreach (var summary in queryResult.PagedRows)
            {
                tableRows.Add(await BuildTableData(summary));
            }

            return new ImportWorklistResult
            {
                Results = tableRows,
                TotalCount = queryResult.TotalCount,
                PageNumber = pageNumber,
                PageSize = PageSize
            };
        }

        private async Task<ImportWorklistTableData> BuildTableData(ImportWorklistSummary summary)
        {
            var notification = await importNotificationRepository.Get(summary.NotificationId);

            // Calculate decision required date if not stored
            var decisionRequiredDate = summary.DecisionRequiredDate;
            if (!decisionRequiredDate.HasValue && summary.AcknowledgedDate.HasValue)
            {
                var assessment = await importNotificationAssessmentRepository.GetByNotification(summary.NotificationId);
                if (assessment != null)
                {
                    decisionRequiredDate = await decisionRequiredByCalculator.GetDecisionRequiredByDate(assessment);
                }
            }

            // Once consented there is no deadline left to count down to, so the decision required date passing
            // must not show the notification as "Overdue".
            // Otherwise returns either number of days or "Overdue", as for "Notifications requiring attention".
            string daysRemaining = null;
            if (summary.ConsentedDate.HasValue)
            {
                daysRemaining = DaysRemainingNotApplicable;
            }
            else if (decisionRequiredDate.HasValue)
            {
                daysRemaining = daysRemainingCalculator.Calculate(decisionRequiredDate.Value);
            }

            // Calculate the end of the In Assessment period which is whenever the 
            // status changes to Consented, Objected or Withdrawn - whichever comes first
            // This may not be the date represented - e.g. If a Withdrawn notification is shown the earliest 
            // date may be Consented as this was the status which brought the notification out of "In Assessment"
            DateTime? outOfAssessment = GetOutOfAssessmentDate(summary.ConsentedDate, summary.ObjectedDate, summary.WithdrawnDate);

            // Calculate working days in assessment from date picked up by officer to today
            int? workingDaysInAssessment = null;
            if (summary.DatePickedUpByOfficer.HasValue)
            {
                workingDaysInAssessment = workingDayCalculator.GetWorkingDays(
                    summary.DatePickedUpByOfficer.Value,
                    outOfAssessment.Value,
                    false,
                    notification.CompetentAuthority);
            }

            return new ImportWorklistTableData
            {
                NotificationId = summary.NotificationId,
                NotificationNumber = summary.NotificationNumber,
                Exporter = summary.Exporter,
                Officer = summary.Officer,
                DatePickedUpByOfficer = summary.DatePickedUpByOfficer,
                NotificationReceivedDate = summary.NotificationReceivedDate,
                AcknowledgedDate = summary.AcknowledgedDate,
                ConsentedDate = summary.ConsentedDate,
                DecisionRequiredDate = decisionRequiredDate,
                Status = summary.Status,
                WorkingDaysInAssessment = workingDaysInAssessment,
                DaysRemaining = daysRemaining,
                LastCommentDate = summary.LastCommentDate,
                FinancialGuaranteeStatus = summary.FinancialGuaranteeStatus,
                FinancialGuaranteeStatusDescription = summary.FinancialGuaranteeStatusDescription,
                LastCommentUser = summary.LastCommentUser
            };
        }

        internal DateTime? GetOutOfAssessmentDate(DateTime? consentedDate, DateTime? objectedDate, DateTime? withdrawnDate)
        {
            DateTime? outOfAssessment = new[] { consentedDate, objectedDate, withdrawnDate, SystemTime.UtcNow }.Min();

            return outOfAssessment;
        }
    }
}