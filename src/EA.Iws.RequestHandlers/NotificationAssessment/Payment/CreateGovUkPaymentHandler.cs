namespace EA.Iws.RequestHandlers.NotificationAssessment.Payment
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using Core.Notification;
    using DataAccess;
    using Domain.NotificationApplication;
    using Domain.NotificationAssessment;
    using Domain.Security;
    using EA.Iws.Api.Client.GovUkPay;
    using Prsd.Core;
    using Prsd.Core.Domain;
    using Prsd.Core.Mediator;
    using Requests.NotificationAssessment.Payment;

    internal class CreateGovUkPaymentHandler : IRequestHandler<CreateGovUkPayment, CreateGovUkPaymentResult>
    {
        private const string CancelledStatus = "cancelled";

        private readonly INotificationApplicationAuthorization authorization;
        private readonly INotificationApplicationRepository notificationApplicationRepository;
        private readonly INotificationTransactionCalculator transactionCalculator;
        private readonly IGovUkPaySessionRepository paySessionRepository;
        private readonly GovUkPaySessionSettlement settlement;
        private readonly IGovUkPayConfiguration configuration;
        private readonly IPayClient payClient;
        private readonly IwsContext context;
        private readonly IUserContext userContext;

        public CreateGovUkPaymentHandler(INotificationApplicationAuthorization authorization,
            INotificationApplicationRepository notificationApplicationRepository,
            INotificationTransactionCalculator transactionCalculator,
            IGovUkPaySessionRepository paySessionRepository,
            GovUkPaySessionSettlement settlement,
            IGovUkPayConfiguration configuration,
            IPayClient payClient,
            IwsContext context,
            IUserContext userContext)
        {
            this.authorization = authorization;
            this.notificationApplicationRepository = notificationApplicationRepository;
            this.transactionCalculator = transactionCalculator;
            this.paySessionRepository = paySessionRepository;
            this.settlement = settlement;
            this.configuration = configuration;
            this.payClient = payClient;
            this.context = context;
            this.userContext = userContext;
        }

        public async Task<CreateGovUkPaymentResult> HandleAsync(CreateGovUkPayment message)
        {
            await authorization.EnsureAccessAsync(message.NotificationId);

            // The GOV.UK Pay account belongs to the Environment Agency, so taking a payment for
            // another competent authority's notification would send the money to the wrong body.
            var competentAuthority = await notificationApplicationRepository.GetNotificationCompetentAuthority(message.NotificationId);

            if (competentAuthority != UKCompetentAuthority.England)
            {
                throw new InvalidOperationException(string.Format(
                    "Online payment is not available for notification {0} because its competent authority is {1}",
                    message.NotificationId,
                    competentAuthority));
            }

            // The user may have paid without coming back to the return URL, so earlier payments are
            // settled before the balance is read; otherwise they would be charged twice.
            var unfinished = await SettleFinishedPayments(message.NotificationId);

            var balance = await transactionCalculator.Balance(message.NotificationId);
            var amountInPence = balance > 0 ? decimal.ToInt32(decimal.Round(balance * 100m)) : 0;

            // An unfinished payment for an amount that is no longer owed must not be completed.
            var stale = unfinished.Where(u => u.Value.Amount != amountInPence).ToList();

            foreach (var payment in stale)
            {
                await payClient.CancelPayment(payment.Key.PaymentId);
                payment.Key.UpdateStatus(CancelledStatus, true, SystemTime.UtcNow);
            }

            if (stale.Any())
            {
                await context.SaveChangesAsync();
            }

            if (balance <= 0)
            {
                return new CreateGovUkPaymentResult { AlreadyPaid = true };
            }

            var resumable = unfinished.Except(stale).ToList();

            if (resumable.Any())
            {
                return ResumeOrReportInProgress(resumable.First().Key, resumable.First().Value);
            }

            var notificationNumber = await notificationApplicationRepository.GetNumber(message.NotificationId);

            var secureToken = Guid.NewGuid().ToString("N");
            var description = string.Format(configuration.Description, notificationNumber);
            var returnUrl = string.Format(configuration.ReturnUrlFormat, message.NotificationId, secureToken);

            var createPaymentRequest = new CreateCardPaymentRequest
            {
                Amount = amountInPence,
                Reference = notificationNumber,
                Description = description,
                ReturnUrl = returnUrl
            };

            var paymentResult = await payClient.CreatePayment(createPaymentRequest);

            var session = new GovUkPaySession(message.NotificationId,
                paymentResult.PaymentId,
                notificationNumber,
                secureToken,
                balance,
                userContext.UserId,
                SystemTime.UtcNow);

            paySessionRepository.Add(session);

            await context.SaveChangesAsync();

            return new CreateGovUkPaymentResult
            {
                NotificationNumber = notificationNumber,
                SecureToken = secureToken,
                Amount = balance,
                Description = description,
                NextUrl = paymentResult.NextUrl
            };
        }

        private async Task<IList<KeyValuePair<GovUkPaySession, PaymentWithAllLinks>>> SettleFinishedPayments(Guid notificationId)
        {
            var unfinished = new List<KeyValuePair<GovUkPaySession, PaymentWithAllLinks>>();
            var settledAny = false;

            foreach (var session in await paySessionRepository.GetInProgressByNotificationId(notificationId))
            {
                var payment = await payClient.GetPayment(session.PaymentId);

                if (!payment.State.Finished)
                {
                    unfinished.Add(new KeyValuePair<GovUkPaySession, PaymentWithAllLinks>(session, payment));
                    continue;
                }

                await settlement.Settle(session,
                    payment.State.Status,
                    payment.State.Finished,
                    payment.Amount,
                    payment.CreatedDate);

                settledAny = true;
            }

            if (settledAny)
            {
                await context.SaveChangesAsync();
            }

            return unfinished;
        }

        private CreateGovUkPaymentResult ResumeOrReportInProgress(GovUkPaySession session, PaymentWithAllLinks payment)
        {
            var nextUrl = payment.Links != null && payment.Links.NextUrl != null ? payment.Links.NextUrl.Href : null;

            // GOV.UK Pay issues a fresh single-use next_url on each GET; it must only go to the paying user.
            if (session.UserId != userContext.UserId || string.IsNullOrWhiteSpace(nextUrl))
            {
                return new CreateGovUkPaymentResult { PaymentInProgress = true };
            }

            return new CreateGovUkPaymentResult
            {
                NotificationNumber = session.PaymentReference,
                SecureToken = session.SecureToken,
                Amount = session.Amount,
                NextUrl = nextUrl
            };
        }
    }
}