namespace EA.Iws.RequestHandlers.Notification
{
    using System.Data.Entity;
    using System.Threading.Tasks;
    using DataAccess;
    using Domain;
    using Domain.NotificationApplication;
    using Domain.NotificationAssessment;
    using NotificationAssessment.Payment;
    using Prsd.Core.Mapper;
    using Prsd.Core.Mediator;
    using Requests.Notification;

    internal class GetWhatToDoNextPaymentDataForNotificationHandler : IRequestHandler<GetWhatToDoNextPaymentDataForNotification, WhatToDoNextPaymentData>
    {
        private readonly IwsContext context;
        private readonly IMapWithParameter<NotificationApplication, UnitedKingdomCompetentAuthority, WhatToDoNextPaymentData> map;
        private readonly INotificationChargeCalculator chargeCalculator;
        private readonly INotificationTransactionCalculator transactionCalculator;
        private readonly INotificationAssessmentRepository assessmentRepository;
        private readonly GovUkPayReconciliation reconciliation;

        public GetWhatToDoNextPaymentDataForNotificationHandler(IwsContext context, 
            IMapWithParameter<NotificationApplication, UnitedKingdomCompetentAuthority, WhatToDoNextPaymentData> map,
            INotificationChargeCalculator chargeCalculator,
            INotificationTransactionCalculator transactionCalculator,
            INotificationAssessmentRepository assessmentRepository,
            GovUkPayReconciliation reconciliation)
        {
            this.context = context;
            this.map = map;
            this.chargeCalculator = chargeCalculator;
            this.transactionCalculator = transactionCalculator;
            this.assessmentRepository = assessmentRepository;
            this.reconciliation = reconciliation;
        }

        public async Task<WhatToDoNextPaymentData> HandleAsync(GetWhatToDoNextPaymentDataForNotification message)
        {
            var notification = await context.GetNotificationApplication(message.Id);

            // Picks up online payments made by users who never came back to IWS after paying.
            // Runs after the access check above so only users of this notification trigger it.
            await reconciliation.TrySettleFinishedPayments(message.Id);

            var competentAuthority = await context.UnitedKingdomCompetentAuthorities.SingleAsync(
                        n => n.Id == (int)notification.CompetentAuthority);

            var result = map.Map(notification, competentAuthority);

            result.Status = await assessmentRepository.GetStatusByNotificationId(message.Id);

            result.Charge = await chargeCalculator.GetValue(message.Id);

            result.AmountPaid = await transactionCalculator.TotalPaid(message.Id);

            return result;
        }
    }
}
