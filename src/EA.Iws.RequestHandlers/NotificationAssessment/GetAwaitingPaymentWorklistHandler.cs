namespace EA.Iws.RequestHandlers.NotificationAssessment
{
    using System.Threading.Tasks;
    using Core.NotificationAssessment;
    using Domain;
    using Domain.NotificationAssessment;
    using Prsd.Core.Domain;
    using Prsd.Core.Mediator;
    using Requests.NotificationAssessment;

    internal class GetAwaitingPaymentWorklistHandler : IRequestHandler<GetAwaitingPaymentWorklist, AwaitingPaymentWorklistResult>
    {
        private const int PageSize = 25;

        private readonly IAwaitingPaymentWorklistRepository worklistRepository;
        private readonly IInternalUserRepository internalUserRepository;
        private readonly IUserContext userContext;

        public GetAwaitingPaymentWorklistHandler(
            IAwaitingPaymentWorklistRepository worklistRepository,
            IInternalUserRepository internalUserRepository,
            IUserContext userContext)
        {
            this.worklistRepository = worklistRepository;
            this.internalUserRepository = internalUserRepository;
            this.userContext = userContext;
        }

        public async Task<AwaitingPaymentWorklistResult> HandleAsync(GetAwaitingPaymentWorklist message)
        {
            var internalUser = await internalUserRepository.GetByUserId(userContext.UserId);

            var pageNumber = message.PageNumber < 1 ? 1 : message.PageNumber;
            var notificationNumber = string.IsNullOrWhiteSpace(message.NotificationNumber) ? null : message.NotificationNumber;
            var notifier = string.IsNullOrWhiteSpace(message.Notifier) ? null : message.Notifier;

            var queryResult = await worklistRepository.GetByCompetentAuthority(
                internalUser.CompetentAuthority,
                notificationNumber,
                notifier,
                message.NotificationCharge,
                pageNumber,
                PageSize);

            var isFiltered = notificationNumber != null || notifier != null || message.NotificationCharge.HasValue;

            // The unfiltered count comes back on the rows, so it is only missing when a search matched nothing.
            var awaitingPaymentCount = queryResult.AwaitingPaymentCount
                ?? (isFiltered ? await worklistRepository.GetCountByCompetentAuthority(internalUser.CompetentAuthority) : 0);

            return new AwaitingPaymentWorklistResult
            {
                Results = queryResult.PagedRows,
                TotalCount = queryResult.TotalCount,
                AwaitingPaymentCount = awaitingPaymentCount,
                PageNumber = queryResult.PageNumber,
                PageSize = PageSize
            };
        }
    }
}
