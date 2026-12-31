namespace EA.Iws.Domain.NotificationAssessment
{
    using System;
    using System.Collections.Generic;
    using System.Threading.Tasks;

    public interface IGovUkPaySessionRepository
    {
        void Add(GovUkPaySession session);

        Task<GovUkPaySession> GetBySecureToken(string secureToken);

        /// <summary>
        /// Discards unsaved changes to the session and reads its stored values again.
        /// </summary>
        Task Reload(GovUkPaySession session);

        Task<IList<GovUkPaySession>> GetInProgressByNotificationId(Guid notificationId);

        Task<IList<GovUkPaySession>> GetFailedByNotificationId(Guid notificationId);
    }
}