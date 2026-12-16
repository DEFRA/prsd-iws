namespace EA.Iws.RequestHandlers.ImportNotificationAssessment
{
    using System.Threading.Tasks;
    using DataAccess;
    using Domain.ImportNotificationAssessment.Decision;
    using EA.Iws.Domain.ImportNotificationAssessment;
    using Prsd.Core.Mediator;
    using Requests.ImportNotificationAssessment;

    internal class ObjectToImportNotificationHandler : IRequestHandler<ObjectToImportNotification, bool>
    {
        private readonly ObjectImportNotification objectImportNotification;
        private readonly ImportNotificationContext context;
        private readonly IImportNotificationDatesRepository importNotificationDatesRepository;

        public ObjectToImportNotificationHandler(
            ObjectImportNotification objectImportNotification, 
            ImportNotificationContext context,
            IImportNotificationDatesRepository importNotificationDatesRepository)
        {
            this.objectImportNotification = objectImportNotification;
            this.context = context;
            this.importNotificationDatesRepository = importNotificationDatesRepository;
        }

        public async Task<bool> HandleAsync(ObjectToImportNotification message)
        {
            await objectImportNotification.Object(message.Id, message.Date, message.ReasonsForObjection);

            await context.SaveChangesAsync();

            await importNotificationDatesRepository.UpdateImportObjection(message.Id, message.Date, message.ReasonsForObjection);

            return true;
        }
    }
}
