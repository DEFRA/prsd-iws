namespace EA.Iws.RequestHandlers.NotificationAssessment
{
    using Prsd.Core.Mediator;
    using Requests.NotificationAssessment;
    using System.Data.SqlClient;
    using System.Threading.Tasks;
    using Core.NotificationAssessment;
    using DataAccess;
    using Domain.Security;

    internal class GetNotificationAssessmentSummaryInformationHandler : IRequestHandler<GetNotificationAssessmentSummaryInformation, NotificationAssessmentSummaryInformationData>
    {
        private readonly IwsContext context;
        private readonly INotificationApplicationAuthorization authorization;

        public GetNotificationAssessmentSummaryInformationHandler(IwsContext context,
            INotificationApplicationAuthorization authorization)
        {
            this.context = context;
            this.authorization = authorization;
        }

        public async Task<NotificationAssessmentSummaryInformationData> HandleAsync(GetNotificationAssessmentSummaryInformation message)
        {
            // The raw SQL below bypasses the repositories, so the caller's access to the notification is checked here.
            await authorization.EnsureAccessAsync(message.Id);

            return await context.Database.SqlQuery<NotificationAssessmentSummaryInformationData>(
                @"SELECT
                    N.[Id],
                    N.[NotificationNumber] AS [Number],
                    N.[CompetentAuthority],
                    NA.[Status],
                    LA.[Name] AS [Area],
                    FC.[IsInterim],
                    FC.[AllFacilitiesPreconsented]
                FROM
                    [Notification].[Notification] N
                    INNER JOIN [Notification].[NotificationAssessment] NA ON NA.[NotificationApplicationId] = N.[Id]
                    LEFT JOIN [Notification].[Consultation] C 
                        INNER JOIN [Lookup].[LocalArea] LA ON LA.[Id] = C.[LocalAreaId]
                    ON C.[NotificationId] = N.[Id]
                    INNER JOIN [Notification].[FacilityCollection] FC ON FC.[NotificationId] = N.[Id]
                WHERE
                    N.[Id] = @notificationId",
                new SqlParameter("@notificationId", message.Id)).SingleAsync();
        }
    }
}
