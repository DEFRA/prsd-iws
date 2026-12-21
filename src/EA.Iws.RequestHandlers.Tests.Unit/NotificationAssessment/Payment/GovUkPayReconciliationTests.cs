namespace EA.Iws.RequestHandlers.Tests.Unit.NotificationAssessment.Payment
{
    using System;
    using System.Collections.Generic;
    using System.Data.Entity.Infrastructure;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Domain.NotificationAssessment;
    using EA.Iws.Api.Client.GovUkPay;
    using FakeItEasy;
    using RequestHandlers.NotificationAssessment.Payment;
    using Xunit;

    public class GovUkPayReconciliationTests
    {
        private readonly IGovUkPaySessionRepository paySessionRepository;
        private readonly INotificationTransactionRepository transactionRepository;
        private readonly GovUkPaySessionSettlement settlement;
        private readonly IPayClient payClient;
        private readonly TestIwsContext context;
        private readonly GovUkPayReconciliation reconciliation;

        private readonly Guid notificationId = Guid.NewGuid();
        private int payClientsCreated;

        public GovUkPayReconciliationTests()
        {
            paySessionRepository = A.Fake<IGovUkPaySessionRepository>();
            transactionRepository = A.Fake<INotificationTransactionRepository>();
            payClient = A.Fake<IPayClient>();
            context = new TestIwsContext();

            var transactionCalculator = A.Fake<INotificationTransactionCalculator>();
            var notificationAssessmentRepository = A.Fake<INotificationAssessmentRepository>();

            A.CallTo(() => notificationAssessmentRepository.GetByNotificationId(notificationId))
                .Returns(new NotificationAssessment(notificationId));
            A.CallTo(() => transactionRepository.GetTransactions(notificationId))
                .Returns(new List<NotificationTransaction>());
            A.CallTo(() => transactionCalculator.RefundLimit(notificationId)).Returns(decimal.MaxValue);

            settlement = new GovUkPaySessionSettlement(
                new Transaction(notificationAssessmentRepository, transactionRepository, transactionCalculator));

            reconciliation = CreateReconciliation(context);
        }

        [Fact]
        public async Task SettleFinishedPayments_NoSessionsInProgress_DoesNotCreatePayClient()
        {
            SessionsInProgress();

            var unfinished = await reconciliation.SettleFinishedPayments(notificationId);

            Assert.Empty(unfinished);
            Assert.Equal(0, payClientsCreated);
            Assert.Equal(0, context.SaveChangesCount);
        }

        [Fact]
        public async Task SettleFinishedPayments_PaymentSucceeded_RecordsCreditAndSaves()
        {
            var session = Session("payment-1");
            SessionsInProgress(session);
            PaymentIs("payment-1", "success", true, 12550);

            var unfinished = await reconciliation.SettleFinishedPayments(notificationId);

            Assert.Empty(unfinished);
            Assert.True(session.InFinalState);
            A.CallTo(() => transactionRepository.Add(A<NotificationTransaction>.That.Matches(t => t.Credit == 125.50m)))
                .MustHaveHappenedOnceExactly();
            Assert.Equal(1, context.SaveChangesCount);
        }

        [Fact]
        public async Task SettleFinishedPayments_PaymentFailed_ClosesSessionWithoutCredit()
        {
            var session = Session("payment-1");
            SessionsInProgress(session);
            PaymentIs("payment-1", "failed", true, 12550);

            await reconciliation.SettleFinishedPayments(notificationId);

            Assert.True(session.InFinalState);
            A.CallTo(() => transactionRepository.Add(A<NotificationTransaction>.Ignored)).MustNotHaveHappened();
            Assert.Equal(1, context.SaveChangesCount);
        }

        [Fact]
        public async Task SettleFinishedPayments_PaymentNotFinished_ReturnsItAndSavesNothing()
        {
            var session = Session("payment-1");
            SessionsInProgress(session);
            PaymentIs("payment-1", "started", false, 12550);

            var unfinished = await reconciliation.SettleFinishedPayments(notificationId);

            var entry = Assert.Single(unfinished);
            Assert.Same(session, entry.Key);
            Assert.False(session.InFinalState);
            Assert.Equal(0, context.SaveChangesCount);
        }

        [Fact]
        public async Task SettleFinishedPayments_SecondLookupFails_KeepsTheFirstPaymentSaved()
        {
            SessionsInProgress(Session("payment-1"), Session("payment-2"));
            PaymentIs("payment-1", "success", true, 12550);
            A.CallTo(() => payClient.GetPayment("payment-2")).Throws(new HttpRequestException());

            await Assert.ThrowsAsync<HttpRequestException>(() => reconciliation.SettleFinishedPayments(notificationId));

            Assert.Equal(1, context.SaveChangesCount);
        }

        [Fact]
        public async Task TrySettleFinishedPayments_PaymentSucceeded_ReturnsTrue()
        {
            SessionsInProgress(Session("payment-1"));
            PaymentIs("payment-1", "success", true, 12550);

            Assert.True(await reconciliation.TrySettleFinishedPayments(notificationId));
        }

        [Fact]
        public async Task TrySettleFinishedPayments_GovUkPayUnavailable_ReturnsFalseAndLeavesSessionInProgress()
        {
            var session = Session("payment-1");
            SessionsInProgress(session);
            A.CallTo(() => payClient.GetPayment("payment-1")).Throws(new HttpRequestException());

            Assert.False(await reconciliation.TrySettleFinishedPayments(notificationId));
            Assert.False(session.InFinalState);
        }

        [Fact]
        public async Task TrySettleFinishedPayments_GovUkPayTimesOut_ReturnsFalse()
        {
            SessionsInProgress(Session("payment-1"));
            A.CallTo(() => payClient.GetPayment("payment-1")).Throws(new TaskCanceledException());

            Assert.False(await reconciliation.TrySettleFinishedPayments(notificationId));
        }

        [Fact]
        public async Task TrySettleFinishedPayments_AnotherRequestSettledFirst_ReturnsFalse()
        {
            SessionsInProgress(Session("payment-1"));
            PaymentIs("payment-1", "success", true, 12550);

            var conflicting = CreateReconciliation(new ConflictingIwsContext());

            Assert.False(await conflicting.TrySettleFinishedPayments(notificationId));
        }

        [Fact]
        public async Task TrySettleFinishedPayments_UnexpectedError_IsNotSwallowed()
        {
            SessionsInProgress(Session("payment-1"));
            A.CallTo(() => payClient.GetPayment("payment-1")).Throws(new InvalidOperationException());

            await Assert.ThrowsAsync<InvalidOperationException>(() => reconciliation.TrySettleFinishedPayments(notificationId));
        }

        private GovUkPayReconciliation CreateReconciliation(TestIwsContext iwsContext)
        {
            return new GovUkPayReconciliation(paySessionRepository,
                settlement,
                () =>
                {
                    payClientsCreated++;
                    return payClient;
                },
                iwsContext);
        }

        private GovUkPaySession Session(string paymentId)
        {
            return new GovUkPaySession(notificationId, paymentId, "GB1234567", Guid.NewGuid().ToString("N"),
                125.50m, Guid.NewGuid(), DateTime.UtcNow);
        }

        private void SessionsInProgress(params GovUkPaySession[] sessions)
        {
            A.CallTo(() => paySessionRepository.GetInProgressByNotificationId(notificationId))
                .Returns(new List<GovUkPaySession>(sessions));
        }

        private void PaymentIs(string paymentId, string status, bool finished, int amountInPence)
        {
            A.CallTo(() => payClient.GetPayment(paymentId)).Returns(new PaymentWithAllLinks
            {
                PaymentId = paymentId,
                Amount = amountInPence,
                State = new PaymentState { Status = status, Finished = finished }
            });
        }

        private class ConflictingIwsContext : TestIwsContext
        {
            public override Task<int> SaveChangesAsync()
            {
                throw new DbUpdateConcurrencyException();
            }
        }
    }
}
