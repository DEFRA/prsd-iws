namespace EA.Iws.RequestHandlers.NotificationAssessment.Payment
{
    using System;
    using System.Collections.Generic;
    using System.Data.Entity.Infrastructure;
    using System.Net.Http;
    using System.Threading.Tasks;
    using Core.ComponentRegistration;
    using DataAccess;
    using Domain.NotificationAssessment;
    using EA.Iws.Api.Client.GovUkPay;

    /// <summary>
    /// Brings payment sessions that IWS still holds as in progress up to date with GOV.UK Pay.
    /// A user can pay and never come back to the return URL, so the return page cannot be the
    /// only place a payment is recorded.
    /// </summary>
    [AutoRegister]
    internal class GovUkPayReconciliation
    {
        private readonly IGovUkPaySessionRepository paySessionRepository;
        private readonly GovUkPaySessionSettlement settlement;
        private readonly Func<IPayClient> payClientFactory;
        private readonly IwsContext context;

        // The client is created on first use because it cannot be built without GOV.UK Pay settings,
        // and pages that reconcile must still load where online payment is not configured.
        public GovUkPayReconciliation(IGovUkPaySessionRepository paySessionRepository,
            GovUkPaySessionSettlement settlement,
            Func<IPayClient> payClientFactory,
            IwsContext context)
        {
            this.paySessionRepository = paySessionRepository;
            this.settlement = settlement;
            this.payClientFactory = payClientFactory;
            this.context = context;
        }

        /// <summary>
        /// Records the outcome of every in-progress payment that GOV.UK Pay reports as finished.
        /// </summary>
        /// <returns>The payments that are still unfinished, with their current GOV.UK Pay state.</returns>
        public async Task<IList<KeyValuePair<GovUkPaySession, PaymentWithAllLinks>>> SettleFinishedPayments(Guid notificationId)
        {
            var unfinished = new List<KeyValuePair<GovUkPaySession, PaymentWithAllLinks>>();

            var sessions = await paySessionRepository.GetInProgressByNotificationId(notificationId);

            if (sessions == null || sessions.Count == 0)
            {
                return unfinished;
            }

            var payClient = payClientFactory();

            foreach (var session in sessions)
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

                // Saved one at a time so a later failure does not lose a payment already settled.
                await context.SaveChangesAsync();
            }

            return unfinished;
        }

        /// <summary>
        /// Reconciles for a page that only displays payment data. A GOV.UK Pay outage must not stop
        /// the page loading; the sessions stay in progress and are picked up on the next attempt.
        /// </summary>
        /// <returns>False when reconciliation could not be completed.</returns>
        public async Task<bool> TrySettleFinishedPayments(Guid notificationId)
        {
            try
            {
                await SettleFinishedPayments(notificationId);
                return true;
            }
            catch (HttpRequestException)
            {
                // Already logged by the GOV.UK Pay client.
                return false;
            }
            catch (TaskCanceledException)
            {
                // The request to GOV.UK Pay timed out; already logged by the client.
                return false;
            }
            catch (DbUpdateConcurrencyException)
            {
                // Another request changed the session or the assessment first, and this save was rolled
                // back as a whole. If the payment is still unrecorded the session stays in progress and
                // the next attempt picks it up. The context still holds the rejected changes, so callers
                // must not save on it afterwards.
                return false;
            }
        }
    }
}
