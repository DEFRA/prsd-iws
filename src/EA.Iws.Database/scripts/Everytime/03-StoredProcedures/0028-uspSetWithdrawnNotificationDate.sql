IF OBJECT_ID('[ImportNotification].[uspSetWithdrawnNotificationDate]') IS NULL
    EXEC('CREATE PROCEDURE [ImportNotification].[uspSetWithdrawnNotificationDate] AS SET NOCOUNT ON;')
GO

ALTER PROCEDURE [ImportNotification].[uspSetWithdrawnNotificationDate]
  @NotificationId	UNIQUEIDENTIFIER
 ,@WithdrawnDate	DATE
AS
BEGIN

	SET NOCOUNT ON;

	UPDATE	nd
	SET		nd.WithdrawnDate	= @WithdrawnDate
	FROM	[ImportNotification].[NotificationDates] nd
	INNER JOIN
			[ImportNotification].[NotificationAssessment] na
		ON	na.Id = nd.NotificationAssessmentId
	WHERE	na.NotificationApplicationId = @NotificationId;

END	 