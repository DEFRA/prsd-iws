namespace EA.Iws.RequestHandlers.Tests.Unit.NotificationAssessment
{
    using System;
    using System.Security;
    using System.Threading.Tasks;
    using Domain.Security;
    using FakeItEasy;
    using RequestHandlers.NotificationAssessment;
    using Requests.NotificationAssessment;
    using Xunit;

    public class GetNotificationAssessmentSummaryInformationHandlerTests
    {
        private readonly GetNotificationAssessmentSummaryInformationHandler handler;
        private readonly INotificationApplicationAuthorization authorization;

        private readonly Guid notificationId = Guid.NewGuid();

        public GetNotificationAssessmentSummaryInformationHandlerTests()
        {
            authorization = A.Fake<INotificationApplicationAuthorization>();

            handler = new GetNotificationAssessmentSummaryInformationHandler(new TestIwsContext(), authorization);
        }

        [Fact]
        public async Task HandleAsync_UserHasNoAccessToNotification_ThrowsSecurityException()
        {
            A.CallTo(() => authorization.EnsureAccessAsync(notificationId)).Throws(new SecurityException());

            await Assert.ThrowsAsync<SecurityException>(() =>
                handler.HandleAsync(new GetNotificationAssessmentSummaryInformation(notificationId)));
        }

        [Fact]
        public async Task HandleAsync_ChecksAccessToTheRequestedNotification()
        {
            A.CallTo(() => authorization.EnsureAccessAsync(A<Guid>.Ignored)).Throws(new SecurityException());

            await Assert.ThrowsAsync<SecurityException>(() =>
                handler.HandleAsync(new GetNotificationAssessmentSummaryInformation(notificationId)));

            A.CallTo(() => authorization.EnsureAccessAsync(notificationId)).MustHaveHappenedOnceExactly();
        }
    }
}
