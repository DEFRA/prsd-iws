IF OBJECT_ID('[ImportNotification].[uspSetObjectionNotificationDate]') IS NULL
    EXEC('CREATE PROCEDURE [ImportNotification].[uspSetObjectionNotificationDate] AS SET NOCOUNT ON;')
GO

ALTER PROCEDURE [ImportNotification].[uspSetObjectionNotificationDate]
  @NotificationId	UNIQUEIDENTIFIER
 ,@ObjectedDate		DATE
AS
BEGIN

	SET NOCOUNT ON;

	UPDATE	nd
	SET		nd.ObjectedDate		= @ObjectedDate
	FROM	[ImportNotification].[NotificationDates] nd
	INNER JOIN
			[ImportNotification].[NotificationAssessment] na
		ON	na.Id = nd.NotificationAssessmentId
	WHERE	na.NotificationApplicationId = @NotificationId;

END	 