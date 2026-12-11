namespace EA.Iws.Domain.NotificationAssessment
{
    using System.Threading.Tasks;
    using Core.Notification;

    public interface IAwaitingPaymentWorklistRepository
    {
        Task<AwaitingPaymentWorklistQueryResult> GetByCompetentAuthority(
            UKCompetentAuthority competentAuthority,
            string notificationNumber,
            string notifier,
            decimal? notificationCharge,
            int pageNumber,
            int pageSize);

        Task<int> GetCountByCompetentAuthority(UKCompetentAuthority competentAuthority);
    }
}
