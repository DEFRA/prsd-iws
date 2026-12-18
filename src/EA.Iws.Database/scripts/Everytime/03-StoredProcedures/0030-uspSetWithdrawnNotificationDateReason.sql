IF OBJECT_ID('[ImportNotification].[uspSetWithdrawnNotificationDateReason]') IS NULL
    EXEC('CREATE PROCEDURE [ImportNotification].[uspSetWithdrawnNotificationDateReason] AS SET NOCOUNT ON;')
GO

ALTER PROCEDURE [ImportNotification].[uspSetWithdrawnNotificationDateReason]
  @NotificationId	UNIQUEIDENTIFIER
 ,@WithdrawnDate	DATE
 ,@WithdrawnReason	NVARCHAR(4000)
AS
BEGIN

	SET NOCOUNT ON;

	UPDATE	nd
	SET		nd.WithdrawnDate	= @WithdrawnDate,
			nd.WithdrawnReason	= @WithdrawnReason
	FROM	[ImportNotification].[NotificationDates] nd
	INNER JOIN
			[ImportNotification].[NotificationAssessment] na
		ON	na.Id = nd.NotificationAssessmentId
	WHERE	na.NotificationApplicationId = @NotificationId;

END	 