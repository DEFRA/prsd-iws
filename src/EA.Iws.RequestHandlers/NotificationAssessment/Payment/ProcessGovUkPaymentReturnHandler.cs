namespace EA.Iws.RequestHandlers.NotificationAssessment.Payment
{
    using System;
    using System.Data.Entity.Infrastructure;
    using System.Threading.Tasks;
    using DataAccess;
    using Domain.NotificationAssessment;
    using Domain.Security;
    using EA.Iws.Api.Client.GovUkPay;
    using Prsd.Core.Mediator;
    using Requests.NotificationAssessment.Payment;

    internal class ProcessGovUkPaymentReturnHandler : IRequestHandler<ProcessGovUkPaymentReturn, ProcessGovUkPaymentReturnResult>
    {
        private readonly IGovUkPaySessionRepository paySessionRepository;
        private readonly INotificationApplicationAuthorization authorization;
        private readonly GovUkPaySessionSettlement settlement;
        private readonly IwsContext context;
        private readonly IPayClient payClient;

        public ProcessGovUkPaymentReturnHandler(IGovUkPaySessionRepository paySessionRepository,
            INotificationApplicationAuthorization authorization,
            GovUkPaySessionSettlement settlement,
            IwsContext context,
            IPayClient payClient)
        {
            this.paySessionRepository = paySessionRepository;
            this.authorization = authorization;
            this.settlement = settlement;
            this.context = context;
            this.payClient = payClient;
        }

        public async Task<ProcessGovUkPaymentReturnResult> HandleAsync(ProcessGovUkPaymentReturn message)
        {
            var session = await paySessionRepository.GetBySecureToken(message.SecureToken);

            if (session == null)
            {
                throw new InvalidOperationException("Payment session not found");
            }

            await authorization.EnsureAccessAsync(session.NotificationId);

            if (session.InFinalState)
            {
                return StoredResult(session);
            }

            var payment = await payClient.GetPayment(session.PaymentId);

            var success = await settlement.Settle(session, payment.State.Status, payment.State.Finished, payment.Amount, payment.CreatedDate);

            try
            {
                await context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // Another request for the same return URL (a second tab or a refresh) may have settled
                // this payment first. Nothing from this request was saved, so report what that one stored.
                await paySessionRepository.Reload(session);

                if (!session.InFinalState)
                {
                    throw;
                }

                return StoredResult(session);
            }

            return new ProcessGovUkPaymentReturnResult
            {
                NotificationId = session.NotificationId,
                Success = success,
                PaymentReference = session.PaymentReference,
                Amount = success ? payment.Amount / 100m : session.Amount
            };
        }

        private static ProcessGovUkPaymentReturnResult StoredResult(GovUkPaySession session)
        {
            return new ProcessGovUkPaymentReturnResult
            {
                NotificationId = session.NotificationId,
                Success = session.Status == "success",
                PaymentReference = session.PaymentReference,
                Amount = session.Amount
            };
        }
    }
}