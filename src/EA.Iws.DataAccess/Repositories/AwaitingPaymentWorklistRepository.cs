namespace EA.Iws.DataAccess.Repositories
{
    using System;
    using System.Data.SqlClient;
    using System.Linq;
    using System.Threading.Tasks;
    using Core.Notification;
    using Core.NotificationAssessment;
    using Domain.NotificationAssessment;

    internal class AwaitingPaymentWorklistRepository : IAwaitingPaymentWorklistRepository
    {
        private readonly IwsContext context;

        public AwaitingPaymentWorklistRepository(IwsContext context)
        {
            this.context = context;
        }

        public async Task<AwaitingPaymentWorklistQueryResult> GetByCompetentAuthority(
            UKCompetentAuthority competentAuthority,
            string notificationNumber,
            string notifier,
            decimal? notificationCharge,
            int pageNumber,
            int pageSize)
        {
            var parameters = new[]
            {
                new SqlParameter("@CompetentAuthority", (int)competentAuthority),
                new SqlParameter("@NotificationNumber", (object)notificationNumber ?? DBNull.Value),
                new SqlParameter("@Notifier", (object)notifier ?? DBNull.Value),
                new SqlParameter("@NotificationCharge", (object)notificationCharge ?? DBNull.Value),
                new SqlParameter("@PageNumber", pageNumber),
                new SqlParameter("@PageSize", pageSize)
            };

            var results = await context.Database.SqlQuery<AwaitingPaymentWorklistRow>(
                @"EXEC [Notification].[uspGetAwaitingPaymentWorklist]
                    @CompetentAuthority,
                    @NotificationNumber,
                    @Notifier,
                    @NotificationCharge,
                    @PageNumber,
                    @PageSize",
                parameters).ToListAsync();

            var firstRow = results.FirstOrDefault();

            return new AwaitingPaymentWorklistQueryResult
            {
                TotalCount = firstRow == null ? 0 : firstRow.TotalCount,
                AwaitingPaymentCount = firstRow == null ? (int?)null : firstRow.AwaitingPaymentCount,
                PageNumber = firstRow == null ? 1 : firstRow.PageNumber,
                PagedRows = results.Select(x => new AwaitingPaymentWorklistTableData
                {
                    NotificationId = x.NotificationId,
                    IsImport = x.IsImport,
                    NotificationNumber = x.NotificationNumber,
                    Notifier = x.Notifier,
                    DateSubmitted = x.DateSubmitted,
                    NotificationCharge = x.NotificationCharge,
                    AmountPaid = x.AmountPaid
                }).ToArray()
            };
        }

        public async Task<int> GetCountByCompetentAuthority(UKCompetentAuthority competentAuthority)
        {
            // Every row carries the total, so one unfiltered row is enough to read it
            var result = await GetByCompetentAuthority(competentAuthority, null, null, null, 1, 1);

            return result.AwaitingPaymentCount ?? 0;
        }
    }
}
