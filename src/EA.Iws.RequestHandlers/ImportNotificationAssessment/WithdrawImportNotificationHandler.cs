namespace EA.Iws.RequestHandlers.ImportNotificationAssessment
{
    using System.Threading.Tasks;
    using DataAccess;
    using EA.Iws.Domain.ImportNotificationAssessment;
    using Prsd.Core.Mediator;
    using Requests.ImportNotificationAssessment;

    internal class WithdrawImportNotificationHandler : IRequestHandler<WithdrawImportNotification, bool>
    {
        private readonly Domain.ImportNotificationAssessment.Decision.WithdrawImportNotification withdrawImportNotification;
        private readonly ImportNotificationContext context;
        private readonly IImportNotificationDatesRepository importNotificationDatesRepository;

        public WithdrawImportNotificationHandler(Domain.ImportNotificationAssessment.Decision.WithdrawImportNotification withdrawImportNotification,
            ImportNotificationContext context,
            IImportNotificationDatesRepository importNotificationDatesRepository)
        {
            this.withdrawImportNotification = withdrawImportNotification;
            this.context = context;
            this.importNotificationDatesRepository = importNotificationDatesRepository;
        }

        public async Task<bool> HandleAsync(WithdrawImportNotification message)
        {
            var result = await withdrawImportNotification.Withdraw(message.ImportNotificationId, message.Date, message.Reasons);

            await context.SaveChangesAsync();

            await importNotificationDatesRepository.UpdateImportWithdrawl(message.ImportNotificationId, message.Date, message.Reasons);

            return true;
        }
    }
}
