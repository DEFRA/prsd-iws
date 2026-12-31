namespace EA.Iws.RequestHandlers.Admin.KeyDates
{
    using System.Threading.Tasks;
    using Domain.ImportNotification;
    using Domain.ImportNotificationAssessment;
    using Domain.ImportNotificationAssessment.Decision;
    using Prsd.Core.Mediator;
    using Requests.Admin.KeyDates;

    internal class SetimportKeyDatesOverrideHandler : IRequestHandler<SetImportKeyDatesOverride, Unit>
    {
        private readonly IKeyDatesOverrideRepository repository;
        private readonly IImportNotificationAssessmentRepository assessmentRepository;
        private readonly IImportNotificationDatesRepository datesRepository;
        private readonly DecisionRequiredBy decisionRequiredBy;

        public SetimportKeyDatesOverrideHandler(IKeyDatesOverrideRepository repository,
            IImportNotificationAssessmentRepository assessmentRepository,
            IImportNotificationDatesRepository datesRepository,
            DecisionRequiredBy decisionRequiredBy)
        {
            this.repository = repository;
            this.assessmentRepository = assessmentRepository;
            this.datesRepository = datesRepository;
            this.decisionRequiredBy = decisionRequiredBy;
        }

        public async Task<Unit> HandleAsync(SetImportKeyDatesOverride message)
        {
            var assessment = await assessmentRepository.GetByNotification(message.Data.NotificationId);
            var currentDecisionRequiredByDate = await decisionRequiredBy.GetDecisionRequiredByDate(assessment);

            if (currentDecisionRequiredByDate != message.Data.DecisionRequiredByDate)
            {
                await repository.SetDecisionRequiredByDateForNotification(assessment.Id, message.Data.DecisionRequiredByDate);
            }

            await repository.SetKeyDatesForNotification(message.Data);

            if (message.Data.ObjectedDate != null)
            {
                await datesRepository.UpdateImportObjectionDate(assessment.Id, message.Data.ObjectedDate.Value);
            }

            if (message.Data.WithdrawnDate != null)
            {
                await datesRepository.UpdateImportWithdrawlDate(assessment.Id, message.Data.WithdrawnDate.Value);
            }

            return Unit.Value;
        }
    }
}