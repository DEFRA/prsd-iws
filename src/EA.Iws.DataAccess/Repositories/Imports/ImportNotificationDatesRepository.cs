namespace EA.Iws.DataAccess.Repositories.Imports
{
    using System;
    using System.Collections.Generic;
    using System.Data.SqlClient;
    using System.Linq;
    using System.Text;
    using System.Threading.Tasks;
    using EA.Iws.Core.Shared;
    using EA.Iws.Domain.ImportNotificationAssessment;
    using EA.Iws.Domain.Security;

    internal class ImportNotificationDatesRepository : IImportNotificationDatesRepository
    {
        private readonly INotificationApplicationAuthorization notificationAuthorization;
        private readonly IwsContext context;

        public ImportNotificationDatesRepository(IwsContext context, INotificationApplicationAuthorization notificationAuthorization)
        {
            this.context = context;
            this.notificationAuthorization = notificationAuthorization;
        }

        public async Task UpdateImportObjection(Guid notificationId, DateTime objectedDate, string objectionReason)
        {
            await context.Database.ExecuteSqlCommandAsync(@"[ImportNotification].[uspSetObjectionNotificationDateReason] 
                @NotificationId
                ,@ObjectedDate
                ,@ObjectionReason",
                new SqlParameter("@NotificationId", notificationId),
                new SqlParameter("@ObjectedDate", objectedDate),
                new SqlParameter("@ObjectionReason", objectionReason));
        }

        public async Task UpdateImportWithdrawl(Guid notificationId, DateTime withdrawnDate, string withdrawnReason)
        {
            await context.Database.ExecuteSqlCommandAsync(@"[ImportNotification].[uspSetWithdrawnNotificationDateReason] 
                @NotificationId
                ,@WithdrawnDate
                ,@WithdrawnReason",
                new SqlParameter("@NotificationId", notificationId),
                new SqlParameter("@WithdrawnDate", withdrawnDate),
                new SqlParameter("@WithdrawnReason", withdrawnReason));
        }

        public async Task UpdateImportObjectionDate(Guid notificationId, DateTime objectedDate)
        {
            await context.Database.ExecuteSqlCommandAsync(@"[ImportNotification].[uspSetObjectionNotificationDate] 
                @NotificationId
                ,@ObjectedDate",
                new SqlParameter("@NotificationId", notificationId),
                new SqlParameter("@ObjectedDate", objectedDate));
        }

        public async Task UpdateImportWithdrawlDate(Guid notificationId, DateTime withdrawnDate)
        {
            await context.Database.ExecuteSqlCommandAsync(@"[ImportNotification].[uspSetWithdrawnNotificationDate] 
                @NotificationId
                ,@WithdrawnDate",
                new SqlParameter("@NotificationId", notificationId),
                new SqlParameter("@WithdrawnDate", withdrawnDate));
        }
    }
}
