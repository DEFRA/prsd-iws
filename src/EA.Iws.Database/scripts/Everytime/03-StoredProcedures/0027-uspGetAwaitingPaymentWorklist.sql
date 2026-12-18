IF OBJECT_ID('[Notification].[uspGetAwaitingPaymentWorklist]') IS NULL
    EXEC('CREATE PROCEDURE [Notification].[uspGetAwaitingPaymentWorklist] AS SET NOCOUNT ON;')
GO

ALTER PROCEDURE [Notification].[uspGetAwaitingPaymentWorklist]
    @CompetentAuthority INT,
    @NotificationNumber NVARCHAR(50) = NULL,
    @Notifier NVARCHAR(3000) = NULL,
    @NotificationCharge DECIMAL(12, 2) = NULL,
    @PageNumber INT = 1,
    @PageSize INT = 25
AS
BEGIN
    SET NOCOUNT ON;

    -- Normalise parameters
    SET @NotificationNumber = NULLIF(LTRIM(RTRIM(@NotificationNumber)), '');
    SET @Notifier = NULLIF(LTRIM(RTRIM(@Notifier)), '');

    IF @PageNumber < 1
        SET @PageNumber = 1;

    IF @PageSize < 1
        SET @PageSize = 25;

    -- Submitted notifications for the competent authority with nothing paid, leaving out those
    -- that are withdrawn or file closed: no payment is expected for them.
    -- Total paid is credits minus debits, as shown on the finance management screens.
    CREATE TABLE #AwaitingPayment
    (
        NotificationId UNIQUEIDENTIFIER NOT NULL,
        IsImport BIT NOT NULL,
        NotificationNumber NVARCHAR(50) NOT NULL,
        Notifier NVARCHAR(3000) NULL,
        DateSubmitted DATETIMEOFFSET NOT NULL,
        AmountPaid DECIMAL(18, 2) NOT NULL,
        NotificationCharge DECIMAL(18, 2) NULL
    );

    INSERT INTO #AwaitingPayment (NotificationId, IsImport, NotificationNumber, Notifier, DateSubmitted, AmountPaid)
    SELECT
        N.Id,
        0,
        N.NotificationNumber,
        E.Name,
        Submitted.ChangeDate,
        ISNULL(Paid.TotalPaid, 0)
    FROM [Notification].[Notification] N

    INNER JOIN [Notification].[NotificationAssessment] NA
        ON NA.NotificationApplicationId = N.Id

    LEFT JOIN [Notification].[Exporter] E
        ON E.NotificationId = N.Id

    -- Date the notification first entered Submitted (2)
    CROSS APPLY
    (
        SELECT MIN(NSC.ChangeDate) AS ChangeDate
        FROM [Notification].[NotificationStatusChange] NSC
        WHERE NSC.NotificationAssessmentId = NA.Id
            AND NSC.[Status] = 2
    ) Submitted

    OUTER APPLY
    (
        SELECT SUM(ISNULL(T.Credit, 0)) - SUM(ISNULL(T.Debit, 0)) AS TotalPaid
        FROM [Notification].[Transaction] T
        WHERE T.NotificationId = N.Id
    ) Paid

    WHERE
        N.CompetentAuthority = @CompetentAuthority
        AND NA.[Status] NOT IN (8, 14) -- Withdrawn, FileClosed
        AND Submitted.ChangeDate IS NOT NULL
        AND ISNULL(Paid.TotalPaid, 0) = 0

    UNION ALL

    SELECT
        N.Id,
        1,
        N.NotificationNumber,
        E.Name,
        Submitted.ChangeDate,
        ISNULL(Paid.TotalPaid, 0)
    FROM [ImportNotification].[Notification] N

    INNER JOIN [ImportNotification].[NotificationAssessment] NA
        ON NA.NotificationApplicationId = N.Id

    LEFT JOIN [ImportNotification].[Exporter] E
        ON E.ImportNotificationId = N.Id

    -- Imports are submitted by moving to AwaitingPayment (4); Submitted (3) is never recorded
    CROSS APPLY
    (
        SELECT MIN(NSC.ChangeDate) AS ChangeDate
        FROM [ImportNotification].[NotificationStatusChange] NSC
        WHERE NSC.NotificationAssessmentId = NA.Id
            AND NSC.NewStatus = 4
    ) Submitted

    OUTER APPLY
    (
        SELECT SUM(ISNULL(T.Credit, 0)) - SUM(ISNULL(T.Debit, 0)) AS TotalPaid
        FROM [ImportNotification].[Transaction] T
        WHERE T.NotificationId = N.Id
    ) Paid

    WHERE
        N.CompetentAuthority = @CompetentAuthority
        AND NA.[Status] NOT IN (12, 13) -- Withdrawn, FileClosed
        AND Submitted.ChangeDate IS NOT NULL
        AND ISNULL(Paid.TotalPaid, 0) = 0;

    -- The charge is only calculated for the notifications left after the cheaper checks above
    UPDATE AP
    SET NotificationCharge = P.Price
    FROM #AwaitingPayment AP
    CROSS APPLY [Notification].[GetPricingInfo](AP.NotificationId) P;

    -- No charge means no amount remaining can be calculated
    DELETE FROM #AwaitingPayment
    WHERE NotificationCharge IS NULL;

    -- Everything awaiting payment, before the search filters
    DECLARE @AwaitingPaymentCount INT = (SELECT COUNT(*) FROM #AwaitingPayment);

    DELETE FROM #AwaitingPayment
    WHERE
        (@NotificationNumber IS NOT NULL AND NotificationNumber NOT LIKE '%' + @NotificationNumber + '%')
        OR (@Notifier IS NOT NULL AND (Notifier IS NULL OR Notifier NOT LIKE '%' + @Notifier + '%'))
        OR (@NotificationCharge IS NOT NULL AND NotificationCharge <> @NotificationCharge);

    DECLARE @TotalCount INT = (SELECT COUNT(*) FROM #AwaitingPayment);

    -- A page past the end (a stale link, or a notification paid since the page was loaded) shows the last page
    IF CAST(@PageNumber - 1 AS BIGINT) * @PageSize >= @TotalCount
        SET @PageNumber = CASE WHEN @TotalCount = 0 THEN 1 ELSE (@TotalCount - 1) / @PageSize + 1 END;

    SELECT
        AP.NotificationId,
        AP.IsImport,
        AP.NotificationNumber,
        AP.Notifier,
        AP.DateSubmitted,
        AP.NotificationCharge,
        AP.AmountPaid,
        @TotalCount AS TotalCount,
        @AwaitingPaymentCount AS AwaitingPaymentCount,
        @PageNumber AS PageNumber
    FROM #AwaitingPayment AP

    ORDER BY
        AP.DateSubmitted,
        AP.NotificationNumber,
        AP.NotificationId

    OFFSET (@PageNumber - 1) * @PageSize ROWS
    FETCH NEXT @PageSize ROWS ONLY;
END
GO
