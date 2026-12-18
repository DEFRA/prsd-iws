namespace EA.Iws.Domain.NotificationAssessment
{
    using System;
    using System.Threading.Tasks;
    using Core.ComponentRegistration;
    using Core.NotificationAssessment;
    using Core.Shared;
    using Prsd.Core;

    [AutoRegister]
    public class GovUkPaySessionSettlement
    {
        private const string SuccessStatus = "success";

        private readonly Transaction transaction;

        public GovUkPaySessionSettlement(Transaction transaction)
        {
            this.transaction = transaction;
        }

        /// <summary>
        /// Applies the state GOV.UK Pay reports for a payment to its session and, when the payment
        /// succeeded, records the credit. The credit is the amount GOV.UK Pay took, not the amount requested.
        /// </summary>
        public async Task<bool> Settle(GovUkPaySession session, string status, bool finished, int amountInPence, DateTime? paymentDate)
        {
            Guard.ArgumentNotNull(() => session, session);

            session.UpdateStatus(status, finished, SystemTime.UtcNow);

            if (!finished || status != SuccessStatus)
            {
                return false;
            }

            var transactionData = new NotificationTransactionData
            {
                // A payment can be settled days after it was made, when the user never came back.
                Date = paymentDate.HasValue ? paymentDate.Value.ToUniversalTime() : SystemTime.UtcNow,
                NotificationId = session.NotificationId,
                Credit = amountInPence / 100m,
                PaymentMethod = PaymentMethod.GovPay,
                ReceiptNumber = session.PaymentReference,
                Comments = string.Format("Paid online via GOV.UK Pay. Payment ID: {0}", session.PaymentId)
            };

            await transaction.Save(new NotificationTransaction(transactionData));

            return true;
        }
    }
}