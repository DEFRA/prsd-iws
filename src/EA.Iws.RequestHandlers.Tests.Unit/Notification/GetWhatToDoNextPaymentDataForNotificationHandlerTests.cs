namespace EA.Iws.RequestHandlers.Tests.Unit.Notification
{
    using System;
    using System.Collections.Generic;
    using System.Net.Http;
    using System.Security;
    using System.Threading.Tasks;
    using Core.Notification;
    using Domain;
    using Domain.NotificationApplication;
    using Domain.NotificationAssessment;
    using EA.Iws.Api.Client.GovUkPay;
    using FakeItEasy;
    using Helpers;
    using Prsd.Core.Mapper;
    using RequestHandlers.Notification;
    using RequestHandlers.NotificationAssessment.Payment;
    using Requests.Notification;
    using TestHelpers.DomainFakes;
    using Xunit;

    public class GetWhatToDoNextPaymentDataForNotificationHandlerTests
    {
        private readonly GetWhatToDoNextPaymentDataForNotificationHandler handler;
        private readonly TestIwsContext context;
        private readonly IGovUkPaySessionRepository paySessionRepository;
        private readonly INotificationTransactionRepository transactionRepository;
        private readonly INotificationTransactionCalculator transactionCalculator;
        private readonly IPayClient payClient;

        private readonly Guid notificationId = Guid.NewGuid();
        private readonly TestableNotificationApplication notification;

        public GetWhatToDoNextPaymentDataForNotificationHandlerTests()
        {
            context = new TestIwsContext();
            context.SharedUser = new TestDbSet<SharedUser>();
            paySessionRepository = A.Fake<IGovUkPaySessionRepository>();
            transactionRepository = A.Fake<INotificationTransactionRepository>();
            transactionCalculator = A.Fake<INotificationTransactionCalculator>();
            payClient = A.Fake<IPayClient>();

            notification = new TestableNotificationApplication
            {
                Id = notificationId,
                UserId = TestIwsContext.UserId,
                CompetentAuthority = UKCompetentAuthority.England
            };
            context.NotificationApplications.Add(notification);
            context.UnitedKingdomCompetentAuthorities.Add(new TestableUnitedKingdomCompetentAuthority(
                (int)UKCompetentAuthority.England, null, "England", null));

            var map = A.Fake<IMapWithParameter<NotificationApplication, UnitedKingdomCompetentAuthority, WhatToDoNextPaymentData>>();
            A.CallTo(() => map.Map(A<NotificationApplication>.Ignored, A<UnitedKingdomCompetentAuthority>.Ignored))
                .Returns(new WhatToDoNextPaymentData());

            var assessmentRepository = A.Fake<INotificationAssessmentRepository>();
            A.CallTo(() => assessmentRepository.GetByNotificationId(notificationId))
                .Returns(new NotificationAssessment(notificationId));
            A.CallTo(() => transactionRepository.GetTransactions(notificationId))
                .Returns(new List<NotificationTransaction>());
            A.CallTo(() => transactionCalculator.RefundLimit(notificationId)).Returns(decimal.MaxValue);
            A.CallTo(() => transactionCalculator.TotalPaid(notificationId)).Returns(125.50m);

            var session = new GovUkPaySession(notificationId, "payment-id", "GB1234567",
                Guid.NewGuid().ToString("N"), 125.50m, Guid.NewGuid(), DateTime.UtcNow);
            A.CallTo(() => paySessionRepository.GetInProgressByNotificationId(notificationId))
                .Returns(new List<GovUkPaySession> { session });

            var reconciliation = new GovUkPayReconciliation(paySessionRepository,
                new GovUkPaySessionSettlement(
                    new Transaction(assessmentRepository, transactionRepository, transactionCalculator)),
                () => payClient,
                context);

            handler = new GetWhatToDoNextPaymentDataForNotificationHandler(context,
                map,
                A.Fake<INotificationChargeCalculator>(),
                transactionCalculator,
                assessmentRepository,
                reconciliation);
        }

        [Fact]
        public async Task HandleAsync_OnlinePaymentMadeButUserNeverReturned_RecordsThePayment()
        {
            A.CallTo(() => payClient.GetPayment("payment-id")).Returns(new PaymentWithAllLinks
            {
                PaymentId = "payment-id",
                Amount = 12550,
                State = new PaymentState { Status = "success", Finished = true }
            });

            var result = await handler.HandleAsync(new GetWhatToDoNextPaymentDataForNotification(notificationId));

            A.CallTo(() => transactionRepository.Add(A<NotificationTransaction>.That.Matches(t => t.Credit == 125.50m)))
                .MustHaveHappenedOnceExactly();
            Assert.Equal(1, context.SaveChangesCount);
            Assert.Equal(125.50m, result.AmountPaid);
        }

        [Fact]
        public async Task HandleAsync_GovUkPayUnavailable_StillReturnsPaymentData()
        {
            A.CallTo(() => payClient.GetPayment("payment-id")).Throws(new HttpRequestException());

            var result = await handler.HandleAsync(new GetWhatToDoNextPaymentDataForNotification(notificationId));

            Assert.Equal(125.50m, result.AmountPaid);
            A.CallTo(() => transactionRepository.Add(A<NotificationTransaction>.Ignored)).MustNotHaveHappened();
        }

        [Fact]
        public async Task HandleAsync_UserHasNoAccessToNotification_DoesNotContactGovUkPay()
        {
            notification.UserId = Guid.NewGuid();

            await Assert.ThrowsAsync<SecurityException>(() =>
                handler.HandleAsync(new GetWhatToDoNextPaymentDataForNotification(notificationId)));

            A.CallTo(() => payClient.GetPayment(A<string>.Ignored)).MustNotHaveHappened();
            A.CallTo(() => paySessionRepository.GetInProgressByNotificationId(A<Guid>.Ignored)).MustNotHaveHappened();
        }
    }
}
