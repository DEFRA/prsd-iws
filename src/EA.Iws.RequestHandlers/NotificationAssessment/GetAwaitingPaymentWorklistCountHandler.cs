namespace EA.Iws.RequestHandlers.NotificationAssessment
{
    using System.Threading.Tasks;
    using Domain;
    using Domain.NotificationAssessment;
    using Prsd.Core.Domain;
    using Prsd.Core.Mediator;
    using Requests.NotificationAssessment;

    internal class GetAwaitingPaymentWorklistCountHandler : IRequestHandler<GetAwaitingPaymentWorklistCount, int>
    {
        private readonly IAwaitingPaymentWorklistRepository worklistRepository;
        private readonly IInternalUserRepository internalUserRepository;
        private readonly IUserContext userContext;

        public GetAwaitingPaymentWorklistCountHandler(
            IAwaitingPaymentWorklistRepository worklistRepository,
            IInternalUserRepository internalUserRepository,
            IUserContext userContext)
        {
            this.worklistRepository = worklistRepository;
            this.internalUserRepository = internalUserRepository;
            this.userContext = userContext;
        }

        public async Task<int> HandleAsync(GetAwaitingPaymentWorklistCount message)
        {
            var internalUser = await internalUserRepository.GetByUserId(userContext.UserId);

            return await worklistRepository.GetCountByCompetentAuthority(internalUser.CompetentAuthority);
        }
    }
}
