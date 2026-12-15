namespace EA.Iws.RequestHandlers.NotificationAssessment
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Core.NotificationAssessment;
    using Domain;
    using Domain.NotificationApplication;
    using Domain.NotificationAssessment;
    using Prsd.Core;
    using Prsd.Core.Domain;
    using Prsd.Core.Mediator;
    using Requests.NotificationAssessment;

    internal class GetExportWorklistHandler : IRequestHandler<GetExportWorklist, ExportWorklistResult>
    {
        private const int PageSize = 25;
        private const string DaysRemainingNotApplicable = "N/A";

        private readonly IExportWorklistRepository worklistRepository;
        private readonly INotificationAssessmentRepository notificationAssessmentRepository;
        private readonly INotificationApplicationRepository notificationApplicationRepository;
        private readonly DecisionRequiredBy decisionRequiredByCalculator;
        private readonly DaysRemainingCalculator daysRemainingCalculator;
        private readonly IWorkingDayCalculator workingDayCalculator;
        private readonly IInternalUserRepository internalUserRepository;
        private readonly IUserContext userContext;

        public GetExportWorklistHandler(
            IExportWorklistRepository worklistRepository,
            INotificationAssessmentRepository notificationAssessmentRepository,
            INotificationApplicationRepository notificationApplicationRepository,
            DecisionRequiredBy decisionRequiredByCalculator,
            DaysRemainingCalculator daysRemainingCalculator,
            IWorkingDayCalculator workingDayCalculator,
            IInternalUserRepository internalUserRepository,
            IUserContext userContext)
        {
            this.worklistRepository = worklistRepository;
            this.notificationAssessmentRepository = notificationAssessmentRepository;
            this.notificationApplicationRepository = notificationApplicationRepository;
            this.decisionRequiredByCalculator = decisionRequiredByCalculator;
            this.daysRemainingCalculator = daysRemainingCalculator;
            this.workingDayCalculator = workingDayCalculator;
            this.internalUserRepository = internalUserRepository;
            this.userContext = userContext;
        }

        public async Task<ExportWorklistResult> HandleAsync(GetExportWorklist message)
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

            var tableRows = new List<ExportWorklistTableData>();
            foreach (var summary in queryResult.PagedRows)
            {
                tableRows.Add(await BuildTableData(summary));
            }

            return new ExportWorklistResult
            {
                Results = tableRows,
                TotalCount = queryResult.TotalCount,
                PageNumber = pageNumber,
                PageSize = PageSize
            };
        }

        private async Task<ExportWorklistTableData> BuildTableData(ExportWorklistSummary summary)
        {
            var assessment = await notificationAssessmentRepository.GetByNotificationId(summary.NotificationId);
            var notification = await notificationApplicationRepository.GetById(summary.NotificationId);

            var decisionRequiredBy = await decisionRequiredByCalculator.GetDecisionRequiredByDate(notification, assessment);

            // Once a decision has been made (consented, objected or withdrawn) there is no deadline left to count down to,
            // so the decision required date passing must not show the notification as "Overdue".
            // Otherwise returns either number of days or "Overdue", as for "Notifications requiring attention".
            var decisionMade = summary.ConsentedDate.HasValue || summary.ObjectedDate.HasValue || summary.WithdrawnDate.HasValue;

            string daysRemaining = null;
            if (decisionMade)
            {
                daysRemaining = DaysRemainingNotApplicable;
            }
            else if (decisionRequiredBy.HasValue)
            {
                daysRemaining = daysRemainingCalculator.Calculate(decisionRequiredBy.Value);
            }

            // Calculate the end of the In Assessment period which is whenever the 
            // status changes to Consented, Objected or Withdrawn - whichever comes first
            // This may not be the date represented - e.g. If a Withdrawn notification is shown the earliest 
            // date may be Consented as this was the status which brought the notification out of "In Assessment"
            DateTime? outOfAssessment = new[] { summary.ConsentedDate, summary.ObjectedDate, summary.WithdrawnDate, SystemTime.UtcNow }.Min();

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

            return new ExportWorklistTableData
            {
                NotificationId = summary.NotificationId,
                NotificationNumber = summary.NotificationNumber,
                Notifier = summary.Notifier,
                Officer = summary.Officer,
                DatePickedUpByOfficer = summary.DatePickedUpByOfficer,
                WorkingDaysInAssessment = workingDaysInAssessment,
                TransmittedDate = summary.TransmittedDate,
                AcknowledgedDate = summary.AcknowledgedDate,
                DecisionRequiredDate = decisionRequiredBy,
                DaysRemaining = daysRemaining,
                ConsentedDate = summary.ConsentedDate,
                LastActionDate = summary.LastActionDate,
                LastActionType = summary.LastActionType,
                LastCommentDate = summary.LastCommentDate,
                Status = summary.Status,
                FinancialGuaranteeStatus = summary.FinancialGuaranteeStatus,
                LastCommentUser = summary.LastCommentUser
            };
        }
    }
}