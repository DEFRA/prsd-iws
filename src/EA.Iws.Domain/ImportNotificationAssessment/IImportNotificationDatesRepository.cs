namespace EA.Iws.Domain.ImportNotificationAssessment
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Threading.Tasks;

    public interface IImportNotificationDatesRepository
    {
        Task UpdateImportObjection(Guid notificationId, DateTime objectedDate, string objectionReason);

        Task UpdateImportWithdrawl(Guid notificationId, DateTime withdrawnDate, string withdrawnReason);

        Task UpdateImportObjectionDate(Guid notificationId, DateTime objectedDate);

        Task UpdateImportWithdrawlDate(Guid notificationId, DateTime withdrawnDate);
    }
}
